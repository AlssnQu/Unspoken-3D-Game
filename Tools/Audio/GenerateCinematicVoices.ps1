# Original review dialogue synthesized locally with the installed Windows voices.
Add-Type -AssemblyName System.Speech
$destination = Join-Path $PSScriptRoot '../../Assets/Marco/Cinematics/Voices'
New-Item -ItemType Directory -Path $destination -Force | Out-Null
$lines = @(
    @{id='flashlight_first'; voice='Microsoft Pablo'; text='La encendí demasiado tarde.'},
    @{id='flashlight_second'; voice='Microsoft Pablo'; text='Esta vez, voy a mirar.'},
    @{id='phone_first'; voice='Microsoft Pablo'; text='Otra llamada sin respuesta.'},
    @{id='phone_second'; voice='Microsoft Pablo'; text='Debí contestar.'},
    @{id='notes_first'; voice='Microsoft Pablo'; text='Reconozco la letra. Recuerdo haber apartado la mirada.'},
    @{id='notes_second'; voice='Microsoft Pablo'; text='Sus palabras siguen aquí.'},
    @{id='backpack_first'; voice='Microsoft Pablo'; text='La mochila seguía allí. Nadie había vuelto por ella.'},
    @{id='backpack_second'; voice='Microsoft Pablo'; text='Todavía llevaba sus cosas dentro.'},
    @{id='victim_help'; voice='Microsoft Laura'; text='Profesor, necesito ayuda. Tengo miedo de volver al aula.'},
    @{id='teacher_reply'; voice='Microsoft Pablo'; text='Ahora no tengo tiempo. Vuelve a clase.'}
)
$format = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(48000,[System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen,[System.Speech.AudioFormat.AudioChannel]::Mono)
foreach ($line in $lines) {
    $speech = New-Object System.Speech.Synthesis.SpeechSynthesizer
    try {
        $speech.SelectVoice($line.voice)
        $speech.Rate = -1
        $speech.SetOutputToWaveFile((Join-Path $destination ($line.id + '.wav')), $format)
        $speech.Speak($line.text)
    } finally { $speech.Dispose() }
}
@{ origin='Original review script. Local Windows synthetic voices. Pending team approval.'; sampleRate=48000; lines=$lines } | ConvertTo-Json -Depth 4 | Set-Content -Encoding utf8 (Join-Path $destination 'SCRIPT.json')
Write-Output 'CINEMATIC_VOICES_GENERATED'
