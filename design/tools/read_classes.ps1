# PowerShell 7 includes the Roslyn C# syntax parser.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName Microsoft.CodeAnalysis.CSharp
function Get-Visibility($member) {
    $mods=$member.Modifiers.Text
    if ($mods -contains 'public' -or $member.Parent.Kind().ToString() -eq 'InterfaceDeclaration') {return '+'}
    if ($mods -contains 'protected') {return '#'}
    if ($mods -contains 'internal') {return '~'}
    return '-'
}
function Get-ArgumentsText($list) {
    ($list.Parameters | ForEach-Object {"$($_.Identifier) : $($_.Type)"}) -join ', '
}
$source=Resolve-Path "$PSScriptRoot/../../services"
$all=foreach ($area in 'Identity','Store','Community','Statistics','Shared','Business') {
    foreach ($file in Get-ChildItem "$source/$area/*.cs" | Sort-Object Name) {
        $options=[Microsoft.CodeAnalysis.CSharp.CSharpParseOptions]::Default
        if ($area -eq 'Statistics') { $options=$options.WithPreprocessorSymbols([string[]]@('STATISTICS')) }
        $tree=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText($file.FullName),$options)
        $errors=@($tree.GetDiagnostics() | Where-Object Severity -eq Error)
        if ($errors.Count) {throw "$file $errors"}
        $members=$tree.GetRoot().Members
        if ($members[0] -is [Microsoft.CodeAnalysis.CSharp.Syntax.FileScopedNamespaceDeclarationSyntax]) {$members=$members[0].Members}
        foreach ($type in $members) {
            if ($type -isnot [Microsoft.CodeAnalysis.CSharp.Syntax.TypeDeclarationSyntax]) {continue}
            $name="$($type.Identifier)$($type.TypeParameterList)"
            $attrs=@()
            $methods=@()
            $routes=@()
            if ($type.ParameterList) {
                if ($type.Keyword.Text -eq 'record') {
                    foreach ($arg in $type.ParameterList.Parameters) {$attrs+="+ $($arg.Identifier) : $($arg.Type)"}
                } else {
                    $methods+="+ $($type.Identifier)($(Get-ArgumentsText $type.ParameterList))"
                }
            }
            foreach ($m in $type.Members) {
                $v=Get-Visibility $m
                switch ($m.Kind().ToString()) {
                    PropertyDeclaration { $attrs+="$v $($m.Identifier) : $($m.Type)" }
                    FieldDeclaration {
                        foreach ($field in $m.Declaration.Variables) {$attrs+="$v $($field.Identifier) : $($m.Declaration.Type)"}
                    }
                    MethodDeclaration {
                        foreach ($attribute in $m.AttributeLists.Attributes) {
                            if ("$($attribute.Name)" -match '^Http(Get|Post|Delete|Put|Patch)$') {
                                $verb=$Matches[1].ToUpperInvariant()
                                $path=$attribute.ArgumentList.Arguments[0].Expression.Token.ValueText
                                if (!$path.StartsWith('/')) {
                                    $prefix=($type.AttributeLists.Attributes | Where-Object {$_.Name.ToString() -eq 'Route'}).ArgumentList.Arguments[0].Expression.Token.ValueText
                                    $path="/$prefix/$path"
                                }
                                $access=if ($path.StartsWith('/internal/')) {'Service'}
                                    elseif ($m.AttributeLists.ToString() -match 'Roles="Admin"') {'Admin'}
                                    elseif ($m.AttributeLists.ToString() -match 'Authorize') {'User'}
                                    else {'Anonymous'}
                                $routes+=[pscustomobject]@{verb=$verb;path=$path;access=$access;action=$m.Identifier.Text}
                            }
                        }
                        $methods+="$v $($m.Identifier)$($m.TypeParameterList)($(Get-ArgumentsText $m.ParameterList)) : $($m.ReturnType)"
                    }
                }
            }
            [pscustomobject]@{
                area=$area; routes=$routes; file=$file.Name; name=$name; kind=$type.Keyword.Text
                modifiers=$type.Modifiers.Text -join ' '; attrs=$attrs; methods=$methods
                bases=@($type.BaseList.Types | Where-Object {$_} | ForEach-Object {$_.Type.ToString()})
                identifiers=@($type.DescendantTokens() | Where-Object {$_.RawKind -eq [int][Microsoft.CodeAnalysis.CSharp.SyntaxKind]::IdentifierToken} | ForEach-Object ValueText | Sort-Object -Unique)
            }
        }
    }
}
[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
$all | ConvertTo-Json -Depth 6 -Compress
