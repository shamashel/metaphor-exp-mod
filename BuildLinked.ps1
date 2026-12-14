# Set Working Directory
Split-Path $MyInvocation.MyCommand.Path | Push-Location
[Environment]::CurrentDirectory = $PWD

Remove-Item "$env:RELOADEDIIMODS/Metaphor.DifficultyRewards/*" -Force -Recurse
dotnet publish "./Metaphor.DifficultyRewards.csproj" -c Release -o "$env:RELOADEDIIMODS/Metaphor.DifficultyRewards" /p:OutputPath="./bin/Release" /p:ReloadedILLink="true"

# Restore Working Directory
Pop-Location