param(
    [string]$Configuration = 'Release',
    [string]$OutputDir = 'publish\toolbox'
)

$ErrorActionPreference = 'Stop'

$workspaceRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$frontendRoot = Join-Path $workspaceRoot 'tool-ui'
$backendProject = Join-Path $workspaceRoot 'tool-core\ToolBox.Api\ToolBox.Api.csproj'
$publishOutput = Join-Path $workspaceRoot $OutputDir

function Assert-CommandExists {
    param([string]$Name)

    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
        throw "未找到命令: $Name"
    }
}

Assert-CommandExists 'dotnet'
Assert-CommandExists 'pnpm'

if (-not (Test-Path -LiteralPath $backendProject)) {
    throw "未找到后端项目: $backendProject"
}

if (-not (Test-Path -LiteralPath (Join-Path $frontendRoot 'node_modules'))) {
    Write-Host '检测到前端依赖未安装，开始执行 pnpm install...'
    & pnpm install --dir $frontendRoot
}

if (Test-Path -LiteralPath $publishOutput) {
    Remove-Item -LiteralPath $publishOutput -Recurse -Force
}

New-Item -ItemType Directory -Path $publishOutput | Out-Null

Write-Host "正在发布工具箱到: $publishOutput"
& dotnet publish $backendProject -c $Configuration -o $publishOutput

Write-Host '发布完成。'
Write-Host "可执行目录: $publishOutput"
