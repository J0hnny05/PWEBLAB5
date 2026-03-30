@echo off
echo ======================================
echo Testing go2web CLI Tool
echo ======================================
echo.

echo [TEST 1] Help command (-h)
echo --------------------------------------
dotnet run --project PWEBLAB5/PWEBLAB5.csproj -- -h
echo.
echo.

echo [TEST 2] Fetch HTML (example.com)
echo --------------------------------------
dotnet run --project PWEBLAB5/PWEBLAB5.csproj -- -u https://example.com
echo.
echo.

echo [TEST 3] Fetch JSON API
echo --------------------------------------
dotnet run --project PWEBLAB5/PWEBLAB5.csproj -- -u https://jsonplaceholder.typicode.com/posts/1
echo.
echo.

echo [TEST 4] Test Cache (fetch example.com again)
echo --------------------------------------
dotnet run --project PWEBLAB5/PWEBLAB5.csproj -- -u https://example.com
echo.
echo.

echo [TEST 5] Test HTTP Redirect
echo --------------------------------------
dotnet run --project PWEBLAB5/PWEBLAB5.csproj -- -u http://httpbin.org/redirect/2
echo.
echo.

echo ======================================
echo All basic tests complete!
echo.
echo To test search, run:
echo   dotnet run --project PWEBLAB5/PWEBLAB5.csproj -- -s "your search term"
echo ======================================
pause
