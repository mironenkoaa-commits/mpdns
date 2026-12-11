# Скрипт автоматического получения скриншотов экранов приложения.
# Используется при подготовке отчёта по курсовой работе.
param(
    [string]$ExePath = (Join-Path $PSScriptRoot "..\src\ElectronicsStore.App\bin\Debug\net10.0-windows\ElectronicsStore.App.exe"),
    [string]$OutDir = (Join-Path $PSScriptRoot "..\docs\report\images")
)

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes

Add-Type @"
using System;
using System.Runtime.InteropServices;
public class Win32Api {
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out RECT rect, int size);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    public struct RECT { public int Left, Top, Right, Bottom; }
}
"@

[Win32Api]::SetProcessDPIAware() | Out-Null

$AE = [System.Windows.Automation.AutomationElement]

function Find-ByType {
    param($Root, $ControlType)
    $cond = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, $ControlType)
    return $Root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
}

function Find-AllByType {
    param($Root, $ControlType)
    $cond = New-Object System.Windows.Automation.PropertyCondition($AE::ControlTypeProperty, $ControlType)
    return $Root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $cond)
}

function Invoke-Element {
    param($Element)
    $pattern = $Element.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern)
    $pattern.Invoke()
}

function Select-Element {
    param($Element)
    $pattern = $Element.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern)
    $pattern.Select()
}

function Save-Window {
    param([IntPtr]$Handle, [string]$Path)
    [Win32Api]::SetForegroundWindow($Handle) | Out-Null
    Start-Sleep -Milliseconds 700

    $rect = New-Object Win32Api+RECT
    $dwmRect = New-Object Win32Api+RECT
    # DWMWA_EXTENDED_FRAME_BOUNDS = 9: исключает невидимую рамку окна при масштабировании.
    $dwmResult = [Win32Api]::DwmGetWindowAttribute($Handle, 9, [ref]$dwmRect, [System.Runtime.InteropServices.Marshal]::SizeOf($dwmRect))
    if ($dwmResult -eq 0 -and ($dwmRect.Right - $dwmRect.Left) -gt 0) {
        $rect = $dwmRect
    }
    else {
        [Win32Api]::GetWindowRect($Handle, [ref]$rect) | Out-Null
    }

    $width = $rect.Right - $rect.Left
    $height = $rect.Bottom - $rect.Top
    if ($width -le 0 -or $height -le 0) { throw "Некорректный размер окна" }

    $bitmap = New-Object System.Drawing.Bitmap($width, $height)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bitmap.Size)
    $graphics.Dispose()
    $bitmap.Save($Path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bitmap.Dispose()
    Write-Host "Сохранено: $Path"
}

function Wait-Window {
    param($Process, [int]$TimeoutSeconds = 20)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        $Process.Refresh()
        if ($Process.MainWindowHandle -ne [IntPtr]::Zero) { return $Process.MainWindowHandle }
        Start-Sleep -Milliseconds 400
    }
    throw "Окно приложения не появилось"
}

function Login {
    param([IntPtr]$Handle, [string]$Login, [string]$Password)

    $root = $AE::FromHandle($Handle)
    $edit = Find-ByType -Root $root -ControlType ([System.Windows.Automation.ControlType]::Edit)
    if ($edit -eq $null) { throw "Поле логина не найдено" }

    $edit.SetFocus()
    Start-Sleep -Milliseconds 300
    [System.Windows.Forms.SendKeys]::SendWait($Login)
    [System.Windows.Forms.SendKeys]::SendWait("{TAB}")
    Start-Sleep -Milliseconds 300
    [System.Windows.Forms.SendKeys]::SendWait($Password)

    $buttons = Find-AllByType -Root $root -ControlType ([System.Windows.Automation.ControlType]::Button)
    foreach ($button in $buttons) {
        if ($button.Current.Name -eq "Войти") {
            Invoke-Element $button
            return
        }
    }
    throw "Кнопка входа не найдена"
}

function Select-Nav {
    param([IntPtr]$Handle, [string]$Title)
    $root = $AE::FromHandle($Handle)
    $items = Find-AllByType -Root $root -ControlType ([System.Windows.Automation.ControlType]::ListItem)
    foreach ($item in $items) {
        if ($item.Current.Name -like "*$Title*") {
            Select-Element $item
            return
        }
    }
    throw "Пункт меню '$Title' не найден"
}

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

if (-not (Test-Path $ExePath)) { throw "Не найден файл: $ExePath" }

# Сеанс покупателя
$proc = Start-Process -FilePath $ExePath -PassThru
$loginHandle = Wait-Window $proc
Start-Sleep -Seconds 2
Save-Window $loginHandle (Join-Path $OutDir "01-login.png")

Login -Handle $loginHandle -Login "user" -Password "User123!"
Start-Sleep -Seconds 3

$proc.Refresh()
$mainHandle = $proc.MainWindowHandle
Save-Window $mainHandle (Join-Path $OutDir "02-catalog.png")

$root = $AE::FromHandle($mainHandle)
$addButtons = Find-AllByType -Root $root -ControlType ([System.Windows.Automation.ControlType]::Button)
$added = 0
foreach ($button in $addButtons) {
    if ($button.Current.Name -eq "Добавить в корзину" -and $added -lt 2) {
        Invoke-Element $button
        $added++
        Start-Sleep -Milliseconds 400
    }
}
Start-Sleep -Seconds 1

Select-Nav -Handle $mainHandle -Title "Корзина"
Start-Sleep -Seconds 2
$proc.Refresh()
Save-Window $proc.MainWindowHandle (Join-Path $OutDir "03-cart.png")

$proc.CloseMainWindow() | Out-Null
Start-Sleep -Seconds 2
if (-not $proc.HasExited) { $proc.Kill() }

# Сеанс администратора
$proc = Start-Process -FilePath $ExePath -PassThru
$loginHandle = Wait-Window $proc
Start-Sleep -Seconds 2
Login -Handle $loginHandle -Login "admin" -Password "Admin123!"
Start-Sleep -Seconds 4

$proc.Refresh()
$mainHandle = $proc.MainWindowHandle
Save-Window $mainHandle (Join-Path $OutDir "04-dashboard.png")

Select-Nav -Handle $mainHandle -Title "Товары"
Start-Sleep -Seconds 2
$proc.Refresh()
Save-Window $proc.MainWindowHandle (Join-Path $OutDir "05-admin-products.png")

Select-Nav -Handle $mainHandle -Title "Заказы"
Start-Sleep -Seconds 2
$proc.Refresh()
Save-Window $proc.MainWindowHandle (Join-Path $OutDir "06-admin-orders.png")

Select-Nav -Handle $mainHandle -Title "Категории"
Start-Sleep -Seconds 2
$proc.Refresh()
Save-Window $proc.MainWindowHandle (Join-Path $OutDir "07-admin-categories.png")

$proc.CloseMainWindow() | Out-Null
Start-Sleep -Seconds 2
if (-not $proc.HasExited) { $proc.Kill() }

Write-Host "Готово."
