@echo off
setlocal

set "PROJECT_DIR=D:\Working\MyCSharp3DDemo"
set "GODOT_EXE=D:\Working\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe"
set "BLENDER_EXE=D:\Program Files\blender-5.2.1-windows-x64\blender.exe"
set "BLEND_FILE=D:\BackupVIP\_softwares\Startup.blend"

cd /d "%PROJECT_DIR%"
if %errorlevel% neq 0 (
    echo [ERROR] Project directory not found: "%PROJECT_DIR%"
    pause
    exit /b 1
)

if not exist "Startup.glb" (
    if exist "%BLEND_FILE%" (
        echo === Exporting Startup.glb from Startup.blend ===
        "%BLENDER_EXE%" -b "%BLEND_FILE%" --python-expr "import bpy; bpy.ops.export_scene.gltf(filepath=r'%PROJECT_DIR%\Startup.glb', use_visible=False)"
        if exist "Startup.glb.import" del "Startup.glb.import"
    ) else (
        echo [ERROR] Startup.blend not found at "%BLEND_FILE%"
        pause
        exit /b 1
    )
)

if exist "Startup.glb" (
    if not exist "Startup.glb.import" (
        echo === Importing Startup.glb Headlessly ===
        "%GODOT_EXE%" --headless --path "%PROJECT_DIR%" --import
    )
)

echo === Building C# Solution ===
dotnet build "MyCSharp3DDemo.csproj"
if %errorlevel% neq 0 (
    echo.
    echo [ERROR] Build failed! Fix the compiler errors above before running.
    pause
    exit /b %errorlevel%
)

echo.
echo === Launching Godot Project ===
"%GODOT_EXE%" --path "%PROJECT_DIR%"

endlocal