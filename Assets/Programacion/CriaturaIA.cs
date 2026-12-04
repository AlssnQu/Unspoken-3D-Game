using System;
using UnityEngine;
using UnityEngine.AI;
using LoQueCallaste;

/// <summary>School encounter. Original serialized fields remain compatible with NivelCulpa.</summary>
[RequireComponent(typeof(NavMeshAgent))]
public class CriaturaIA : MonoBehaviour
{
    public enum BehaviourState { Stalking, Investigating, Chasing, Searching, AttackWarning, Suspended, Dormant }
    public Transform jugador;
    public Transform[] puntosRecorrido = Array.Empty<Transform>();
    public float velocidad = 2;
    public float distanciaMinima = 8;
    public float tiempoEntreApariciones = 12;
    public float distanciaDetras = 6;
    [Header("Percepción y persecución")]
    public CreaturePlayerState playerState;
    public Camera playerView;
    public Transform[] blindSpawnPoints = Array.Empty<Transform>();
    public LayerMask obstructionMask = Physics.DefaultRaycastLayers & ~(1 << 31);
    [Min(1)] public float sightRange = 14;
    [Range(30,180)] public float fieldOfView = 105;
    [Min(.1f)] public float recognitionSeconds = .65f;
    [Min(0)] public int guiltToChase = 1;
    [Min(.1f)] public float pursuitMultiplier = 1.65f;
    [Min(.1f)] public float maximumPursuitSpeed = 6.2f;
    [Min(.1f)] public float sightMemorySeconds = 3;
    [Min(.1f)] public float searchSeconds = 6;
    [Header("Ataque anunciado")]
    [Min(.2f)] public float attackRange = 1.4f;
    [Min(.15f)] public float attackWarningSeconds = .75f;
    [Min(.2f)] public float attackCooldown = 1.8f;
    [Min(1)] public float attackDamage = 35;
    public BehaviourState State { get; private set; } = BehaviourState.Stalking;
    public bool FinalChaseActive { get; private set; }
    public bool CanSeePlayer { get; private set; }
    public float Suspicion01 { get; private set; }
    public Vector3 LastKnownPosition { get; private set; }
    public bool NavigationReady => agent && agent.enabled && agent.isOnNavMesh;
    public float PursuitSpeed => Mathf.Min(maximumPursuitSpeed, Mathf.Max(.1f, velocidad) * pursuitMultiplier);
    public event Action<BehaviourState> StateChanged;
    private NavMeshAgent agent;
    private NavMeshPath path;
    private CharacterController playerBody;
    private readonly RaycastHit[] rayHits = new RaycastHit[48];
    private readonly Collider[] overlaps = new Collider[32];
    private int waypoint, searchStep;
    private float apparitionClock, unseen, searchClock, warningClock, cooldown, repathClock;
    private bool initialized, wasSuspended, warnedMissingNavigation;
    private Vector3 searchGoal;
    private void Start() { Initialize(); }
    public void Initialize()
    {
        agent = GetComponent<NavMeshAgent>();
        if (path == null) path = new NavMeshPath();
        if (!jugador) { var p = GameObject.FindGameObjectWithTag("Player"); if (p) jugador = p.transform; }
        if (!playerState && jugador) playerState = jugador.GetComponent<CreaturePlayerState>();
        if (!playerView && jugador) playerView = jugador.GetComponentInChildren<Camera>();
        playerBody=jugador?jugador.GetComponent<CharacterController>():null;
        apparitionClock = Mathf.Max(1, tiempoEntreApariciones); cooldown = .8f; initialized = true;
        if (agent) { agent.updateRotation = true; agent.autoBraking = true; agent.autoRepath = true; }
    }
    private void Update() { Tick(Time.deltaTime); }
    public void Tick(float delta)
    {
        if (!initialized) Initialize();
        if (!jugador || !agent) return;
        if (Time.timeScale <= 0 || delta <= 0 || (playerState && playerState.EncounterSuspended))
        { StopMotor(); ChangeState(BehaviourState.Suspended); wasSuspended = true; return; }
        if (!NavigationReady)
        {
            ChangeState(BehaviourState.Dormant);
            if (!warnedMissingNavigation) { Debug.LogWarning("Criatura: falta NavMesh bajo el actor; hornear la navegación del colegio.", this); warnedMissingNavigation = true; }
            return;
        }
        if (wasSuspended)
        {
            wasSuspended = false; warningClock = 0; cooldown = Mathf.Max(cooldown, 1);
            Suspicion01 = 0; unseen = 0; ChangeState(BehaviourState.Stalking);
        }
        cooldown = Mathf.Max(0, cooldown - delta); repathClock -= delta;
        CanSeePlayer = EvaluateVisibility();
        bool aggressive = FinalChaseActive || Guilt >= guiltToChase;
        if (!aggressive)
        { Suspicion01 = 0; ChangeState(BehaviourState.Stalking); Patrol(true); UpdateApparition(delta); return; }
        bool concealed = playerState && playerState.IsConcealed;
        if (CanSeePlayer && !concealed)
        {
            LastKnownPosition = PlayerGroundPoint; unseen = 0;
            Suspicion01 = Mathf.MoveTowards(Suspicion01, 1, delta / Mathf.Max(.22f, recognitionSeconds - Guilt * .07f));
        }
        else { unseen += delta; Suspicion01 = Mathf.MoveTowards(Suspicion01, 0, delta * .55f); }
        if (FinalChaseActive && !concealed)
        { LastKnownPosition = PlayerGroundPoint; if (State != BehaviourState.AttackWarning) ChangeState(BehaviourState.Chasing); }
        else if (CanSeePlayer && Suspicion01 >= .99f && State != BehaviourState.AttackWarning) ChangeState(BehaviourState.Chasing);
        if (State == BehaviourState.AttackWarning)
        {
            StopMotor(); FacePlayer();
            if (!CanSeePlayer || concealed || DistanceToPlayer > attackRange + .2f)
            { warningClock = 0; ChangeState(BehaviourState.Chasing); return; }
            warningClock += delta;
            if (warningClock >= Mathf.Max(.15f, attackWarningSeconds))
            {
                if (playerState && EvaluateVisibility() && DistanceToPlayer <= attackRange) playerState.TakeDamage(attackDamage);
                cooldown = Mathf.Max(.2f, attackCooldown); warningClock = 0; ChangeState(BehaviourState.Chasing);
            }
            return;
        }
        if (State == BehaviourState.Chasing)
        {
            if (CanSeePlayer && !concealed && DistanceToPlayer <= attackRange && cooldown <= 0)
            { StopMotor(); warningClock = 0; ChangeState(BehaviourState.AttackWarning); return; }
            if ((!FinalChaseActive || concealed) && unseen >= sightMemorySeconds)
            { searchClock = 0; searchStep = 0; searchGoal = LastKnownPosition; ChangeState(BehaviourState.Searching); }
            else { MoveTo(LastKnownPosition, PursuitSpeed, .8f); return; }
        }
        if (State == BehaviourState.Searching)
        {
            searchClock += delta;
            if (searchClock >= searchSeconds) { ChangeState(BehaviourState.Stalking); Suspicion01 = 0; }
            else
            {
                if (!agent.pathPending && (!agent.hasPath || agent.remainingDistance < .4f))
                { float angle = (++searchStep * 137.5f) * Mathf.Deg2Rad; searchGoal = LastKnownPosition + new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle)) * 2.2f; }
                MoveTo(searchGoal, Mathf.Max(.1f, velocidad), .15f); return;
            }
        }
        if (TryHearPlayer(out var heard))
        { LastKnownPosition = heard; ChangeState(BehaviourState.Investigating); MoveTo(heard, Mathf.Max(.1f, velocidad) * 1.1f, .4f); return; }
        if (State == BehaviourState.Investigating)
        {
            if (!agent.pathPending && agent.hasPath && agent.remainingDistance > .5f) return;
            searchClock = 0; searchStep = 0; searchGoal = LastKnownPosition; ChangeState(BehaviourState.Searching); return;
        }
        ChangeState(BehaviourState.Stalking); Patrol(false); UpdateApparition(delta);
    }
    public int Guilt => NivelCulpa.instancia ? Mathf.Max(0, NivelCulpa.instancia.nivelCulpa) : 0;
    private Vector3 PlayerGroundPoint => playerBody && playerBody.enabled
        ? new Vector3(jugador.position.x,playerBody.bounds.min.y+.12f,jugador.position.z):jugador.position;
    private float DistanceToPlayer
    {
        get
        {
            var offset=jugador.position-transform.position;
            if(Mathf.Abs(offset.y)>2)return float.PositiveInfinity;
            offset.y=0;return offset.magnitude;
        }
    }
    private Vector3 Eye => transform.position + Vector3.up * .55f;
    public bool EvaluateVisibility()
    {
        if (!jugador || (playerState && playerState.IsConcealed)) return false;
        Vector3 target = playerView ? playerView.transform.position : jugador.position + Vector3.up * .5f;
        Vector3 direction = target - Eye;
        float range = sightRange + Mathf.Min(8, Guilt * 1.2f);
        if (playerState) { if (playerState.IsCrouched) range *= .62f; if (playerState.FlashlightVisible) range += 5; }
        if (direction.sqrMagnitude > range * range) return false;
        Vector3 flat = direction; flat.y = 0;
        if (flat.sqrMagnitude > 4 && Vector3.Angle(transform.forward, flat) > fieldOfView * .5f) return false;
        return ClearLine(Eye, target);
    }
    public bool ClearLine(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from; float distance = direction.magnitude;
        if (distance < .01f) return true;
        int count = Physics.RaycastNonAlloc(from, direction / distance, rayHits, distance, obstructionMask, QueryTriggerInteraction.Ignore);
        if (count == rayHits.Length) return false;
        for (int i = 0; i < count; i++)
        {
            var hit = rayHits[i]; if (!hit.collider || hit.distance >= distance - .08f) continue;
            var t = hit.collider.transform;
            if (t == transform || t.IsChildOf(transform) || t == jugador || (jugador && t.IsChildOf(jugador))) continue;
            return false;
        }
        return true;
    }
    private bool TryHearPlayer(out Vector3 point)
    {
        point = PlayerGroundPoint;
        if (!playerState || playerState.IsHiding || playerState.MovementSpeed < .2f) return false;
        float radius = playerState.IsCrouched ? 1.4f : playerState.IsSprinting ? 12 : 6;
        if (!ClearLine(Eye, jugador.position + Vector3.up * .3f)) radius *= .45f;
        return Vector3.Distance(Eye, jugador.position) <= radius;
    }
    private void Patrol(bool keepDistance)
    {
        if (keepDistance && DistanceToPlayer <= Mathf.Max(1, distanciaMinima)) { StopMotor(); FacePlayer(); return; }
        if (puntosRecorrido == null || puntosRecorrido.Length == 0) { StopMotor(); return; }
        waypoint %= puntosRecorrido.Length;
        var goal = puntosRecorrido[waypoint]; if (!goal) { waypoint = (waypoint + 1) % puntosRecorrido.Length; return; }
        MoveTo(goal.position, Mathf.Max(.1f, velocidad), .2f);
        if (!agent.pathPending && agent.hasPath && agent.remainingDistance < .5f) waypoint = (waypoint + 1) % puntosRecorrido.Length;
    }
    private void MoveTo(Vector3 destination, float speed, float stoppingDistance)
    {
        if (!NavigationReady) return;
        agent.speed = Mathf.Max(.1f, speed); agent.stoppingDistance = stoppingDistance;
        if (repathClock > 0 && agent.hasPath) { agent.isStopped = false; return; }
        repathClock = .2f;
        if (NavMesh.SamplePosition(destination, out var hit, 2.5f, agent.areaMask)
            && agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete)
        { agent.SetPath(path); agent.isStopped = false; }
        else StopMotor(); // Never fall back to walking straight through walls.
    }
    private void StopMotor() { if (NavigationReady) { agent.isStopped = true; agent.ResetPath(); } }
    private void FacePlayer()
    {
        Vector3 direction = jugador.position - transform.position; direction.y = 0;
        if (direction.sqrMagnitude > .01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 120 * Time.deltaTime);
    }
    private void ChangeState(BehaviourState state) { if (State != state) { State = state; StateChanged?.Invoke(state); } }
    private void UpdateApparition(float delta)
    {
        apparitionClock -= delta; if (apparitionClock > 0) return;
        TryBlindTeleport(); apparitionClock = Mathf.Max(1, tiempoEntreApariciones);
    }
    public bool TryBlindTeleport()
    {
        if (!NavigationReady || !jugador || !playerView || (playerState && (playerState.IsHiding || playerState.EncounterSuspended))) return false;
        if (State == BehaviourState.Chasing || State == BehaviourState.AttackWarning || FinalChaseActive || VisibleToPlayer(transform.position)) return false;
        if (blindSpawnPoints != null) foreach (var candidate in blindSpawnPoints) if (candidate && TryTeleportCandidate(candidate.position)) return true;
        Vector3 behind = PlayerGroundPoint - playerView.transform.forward * Mathf.Max(distanciaMinima, distanciaDetras);
        return TryTeleportCandidate(behind);
    }
    private bool TryTeleportCandidate(Vector3 desired)
    {
        if (!NavMesh.SamplePosition(desired, out var hit, 1.5f, agent.areaMask)) return false;
        Vector3 point = hit.position + Vector3.up * agent.baseOffset;
        Vector3 relative = point - jugador.position; relative.y = 0;
        if (relative.magnitude < Mathf.Max(2.5f, distanciaMinima) || Vector3.Dot(playerView.transform.forward, relative.normalized) > -.2f) return false;
        if (VisibleToPlayer(point) || !agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return false;
        float radius = Mathf.Max(.1f, agent.radius);
        Vector3 bottom = hit.position + Vector3.up * (radius + .08f);
        Vector3 top = hit.position + Vector3.up * Mathf.Max(radius + .08f, agent.height - radius);
        int count = Physics.OverlapCapsuleNonAlloc(bottom,top,radius,overlaps,obstructionMask,QueryTriggerInteraction.Ignore);
        if (count == overlaps.Length) return false;
        for (int i = 0; i < count; i++) if (overlaps[i] && !overlaps[i].transform.IsChildOf(transform) && overlaps[i].transform != transform) return false;
        if (!agent.Warp(hit.position)) return false;
        FacePlayer(); return true;
    }
    private bool VisibleToPlayer(Vector3 position)
    {
        Vector3 from = playerView.transform.position;
        foreach (float height in new[] { -.35f, .65f })
        {
            Vector3 target = position + Vector3.up * height;
            if (Vector3.Angle(playerView.transform.forward,target-from) <= playerView.fieldOfView * playerView.aspect * .6f && ClearLine(from,target)) return true;
        }
        return false;
    }
    public void BeginFinalChase()
    {
        FinalChaseActive = true; Suspicion01 = 1;
        if (jugador) LastKnownPosition = PlayerGroundPoint;
        ChangeState(BehaviourState.Chasing);
    }
    private void OnDisable() { StopMotor(); }
}
