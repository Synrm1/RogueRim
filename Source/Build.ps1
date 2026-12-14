param(
    [string] $RimWorldPath = "${env:ProgramFiles(x86)}\Steam\steamapps\common\RimWorld",
    [string] $HarmonyPath
)
if (!$HarmonyPath) {
    $HarmonyPath = Join-Path $RimWorldPath '..\..\workshop\content\294100\2009463077\1.7\Assemblies\0Harmony.dll'
}
$HarmonyPath = (Resolve-Path -LiteralPath $HarmonyPath -ErrorAction Stop).Path
$ErrorActionPreference = 'Stop'
# PowerShell 7 includes the Roslyn C# compiler. Reference the installed game runtime.
foreach ($lib in 'Microsoft.CodeAnalysis','Microsoft.CodeAnalysis.CSharp') {
    Add-Type -Path (Join-Path $PSHOME "$lib.dll")
}
$trees = [Microsoft.CodeAnalysis.SyntaxTree[]] @(
    foreach ($file in Get-ChildItem $PSScriptRoot -Filter '*.cs') {
        [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText($file.FullName))
    }
)
$references = [Microsoft.CodeAnalysis.MetadataReference[]] @(
    [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($HarmonyPath)
    foreach ($file in Get-ChildItem $RimWorldPath -Filter '*.dll') {
        try { [Reflection.AssemblyName]::GetAssemblyName($file.FullName) | Out-Null }
        catch [BadImageFormatException] { continue }
        [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($file.FullName)
    }
)
$options = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new(
    [Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary
)
$compiler = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create('RimRogue', $trees, $references, $options)
$buffer = [IO.MemoryStream]::new()
try {
    $result = $compiler.Emit($buffer)
    if (!$result.Success) { throw ($result.Diagnostics -join [Environment]::NewLine) }
    $assemblies = Join-Path (Split-Path $PSScriptRoot) 'Assemblies'
    [IO.Directory]::CreateDirectory($assemblies) | Out-Null
    [IO.File]::WriteAllBytes((Join-Path $assemblies 'RimRogue.dll'), $buffer.ToArray())
} finally { $buffer.Dispose() }
