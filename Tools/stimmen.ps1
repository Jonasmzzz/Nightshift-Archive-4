# Spricht die Zeilen aus stimmen.json mit den deutschen Windows-Stimmen (ohne Download).
# Aufruf: powershell -File stimmen.ps1 <stimmen.json> <Zielordner>   -> je Satzteil eine <id>_<nr>.wav
param([string]$Json, [string]$Out)

Add-Type -AssemblyName System.Runtime.WindowsRuntime
[void][Windows.Media.SpeechSynthesis.SpeechSynthesizer, Windows.Media.SpeechSynthesis, ContentType = WindowsRuntime]
$asTask = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
    $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'
})[0]

$synth = New-Object Windows.Media.SpeechSynthesis.SpeechSynthesizer
$voices = [Windows.Media.SpeechSynthesis.SpeechSynthesizer]::AllVoices
$data = Get-Content -Raw -Encoding UTF8 $Json | ConvertFrom-Json
New-Item -ItemType Directory -Force $Out | Out-Null

foreach ($line in $data.lines) {
    $n = 0
    foreach ($part in $line.parts) {
        $voice = $voices | Where-Object { $_.DisplayName -like "*$($part.voice)*" -and $_.Language -eq 'de-DE' } | Select-Object -First 1
        if ($null -eq $voice) { throw "Stimme $($part.voice) fehlt." }
        $synth.Voice = $voice
        $op = $synth.SynthesizeTextToStreamAsync($part.text)
        $task = $asTask.MakeGenericMethod([Windows.Media.SpeechSynthesis.SpeechSynthesisStream]).Invoke($null, @($op))
        $stream = $task.Result
        $net = [System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($stream)
        $file = [System.IO.File]::Create((Join-Path $Out "$($line.id)_$n.wav"))
        $net.CopyTo($file)
        $file.Close()
        $n++
    }
}
"fertig"
