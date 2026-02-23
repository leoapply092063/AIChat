@echo off
echo Updating GitHub...
git add . 
git commit -m "Update from PC"
git push origin main
echo.
echo Done! You can close this window. 
pause