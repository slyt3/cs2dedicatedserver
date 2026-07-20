@echo off
rem Launches the CS2 dedicated server at HIGH process priority.
rem Edit GSLT below if the server should be publicly joinable (get one at
rem https://steamcommunity.com/dev/managegameservers, app 730).
set GSLT=

cd /d "C:\Program Files (x86)\Steam\steamapps\common\Counter-Strike Global Offensive\game\bin\win64"
start "CS2 Server" /high cs2.exe -dedicated -console -usercon -maxplayers 12 +game_type 0 +game_mode 1 +sv_setsteamaccount %GSLT% +map de_mirage +exec server.cfg
