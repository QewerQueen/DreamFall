@echo off
cd /d "%~dp0"
dotnet run --project Content.Server -- --cvar game.defaultpreset=DreamFall --cvar game.map=DreamFallAshford --cvar game.map_pool=DreamFallPool --cvar game.map_rotation=false --cvar game.lobbyenabled=true --cvar game.lobbyduration=30 --cvar net.bindto=127.0.0.1 --cvar net.port=1212 --cvar status.bind=127.0.0.1:1212 --cvar hub.advertise=false --cvar game.hostname=DreamFall
pause
