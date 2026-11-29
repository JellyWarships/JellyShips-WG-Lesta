$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'GameMusicFiles.ps1')
Import-MusicPlayer @('BuiltInSoundtrack.cs')
[void][IO.Directory]::CreateDirectory($gameMusicRuntime)
foreach ($track in (Read-GameMusicJson (Join-Path $gameMusicRoot 'tracks.json'))) {
    if ($track.id -cnotmatch '^[a-z0-9-]+$') { throw '随包歌曲标识无效。' }
    $base = Join-Path $gameMusicRoot $track.id
    $wav = Join-Path $gameMusicRuntime ("builtin-" + $track.id + '.wav')
    if (![IO.File]::Exists("$base.mp3") -or [IO.File]::Exists($wav)) { continue }
    $temp = "$wav.$([Guid]::NewGuid().ToString('N')).tmp"
    try {
        [BuiltInSoundtrack]::Decode("$base.mp3", $temp, [IO.File]::ReadAllBytes("$base.anchor"), $track.drumFrame, $track.frames)
        try { [IO.File]::Move($temp, $wav) }
        catch [IO.IOException] { if (![IO.File]::Exists($wav)) { throw } }
    } finally { [IO.File]::Delete($temp) }
}
