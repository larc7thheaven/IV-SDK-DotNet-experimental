# Lists the public members of the wrapper, one per line. The build compares them with those of the official release: a member that is missing
# or has another signature stops the mods that use it. Needs Windows PowerShell 5.1 (.NET Framework), 32-bit or 64-bit.
param([Parameter(Mandatory)] [string] $Wrapper)

$ErrorActionPreference = 'Stop'
[AppDomain]::CurrentDomain.add_ReflectionOnlyAssemblyResolve({ param($sender, $e) [Reflection.Assembly]::ReflectionOnlyLoad($e.Name) })
$assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom((Resolve-Path $Wrapper).Path)
$flags = [Reflection.BindingFlags] 'Public, NonPublic, Instance, Static, DeclaredOnly'

$lines = foreach ($type in $assembly.GetExportedTypes()) {
    "$($type.FullName)"
    foreach ($member in $type.GetConstructors($flags) + $type.GetMethods($flags) + $type.GetFields($flags)) {
        if (-not ($member.IsPublic -or $member.IsFamily -or $member.IsFamilyOrAssembly)) { continue }
        $value = if ($member -is [Reflection.FieldInfo] -and $member.IsLiteral) { " = $($member.GetRawConstantValue())" }
        $static = if ($member.IsStatic) { ' (static)' }
        "$($type.FullName): $member$static$value"
    }
}
$lines | Sort-Object -Unique -CaseSensitive
