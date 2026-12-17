param([ValidateSet('wifi','bt','hotspot')][string]$Type,[ValidateSet('on','off','check')][string]$Action)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$awaitMethod = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.IsGenericMethod -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation' + [char]96 + '1' } | Select-Object -First 1
function Await($op, [type]$resultType) {
    $task = $awaitMethod.MakeGenericMethod($resultType).Invoke($null, @($op))
    if (!$task.Wait(15000)) { throw 'Windows zamanında yanıt vermedi.' }
    $task.Result
}
try {
    if ($Type -eq 'hotspot') {
        $profile = [Windows.Networking.Connectivity.NetworkInformation,Windows.Networking.Connectivity,ContentType=WindowsRuntime]::GetInternetConnectionProfile()
        if (!$profile) { throw 'Paylaşılacak internet bağlantısı bulunamadı.' }
        $api = [Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager,Windows.Networking.NetworkOperators,ContentType=WindowsRuntime]
        $cap = $api::GetTetheringCapabilityFromConnectionProfile($profile)
        if ($cap -ne 'Enabled') { throw "Etkin nokta kullanılamıyor ($cap)." }
        $mgr = $api::CreateFromConnectionProfile($profile)
        if ($Action -ne 'check' -and $mgr.TetheringOperationalState.ToString() -ne $Action) {
            $op = if ($Action -eq 'on') { $mgr.StartTetheringAsync() } else { $mgr.StopTetheringAsync() }
            $result = Await $op ([Windows.Networking.NetworkOperators.NetworkOperatorTetheringOperationResult,Windows.Networking.NetworkOperators,ContentType=WindowsRuntime])
            if ($result.Status -ne 'Success') { throw "Etkin nokta işlemi başarısız ($($result.Status))." }
        }
        $state = $mgr.TetheringOperationalState
        $name = 'Mobil etkin nokta'
    } else {
        $radio = [Windows.Devices.Radios.Radio,Windows.Devices.Radios,ContentType=WindowsRuntime]
        $listType = [System.Collections.Generic.IReadOnlyList[string]].GetGenericTypeDefinition().MakeGenericType($radio)
        $kind = if ($Type -eq 'wifi') { 'WiFi' } else { 'Bluetooth' }
        $device = @(Await ($radio::GetRadiosAsync()) $listType | Where-Object { $_.Kind -eq $kind }) | Select-Object -First 1
        if (!$device) { throw "$kind aygıtına erişilemedi." }
        if ($Action -ne 'check' -and $device.State.ToString() -ne $Action) {
            $accessType = [Windows.Devices.Radios.RadioAccessStatus,Windows.Devices.Radios,ContentType=WindowsRuntime]
            $access = Await ($radio::RequestAccessAsync()) $accessType
            if ($access -ne 'Allowed') { throw "Windows erişim vermedi ($access)." }
            $desired = [Windows.Devices.Radios.RadioState,Windows.Devices.Radios,ContentType=WindowsRuntime]$Action
            $result = Await ($device.SetStateAsync($desired)) $accessType
            if ($result -ne 'Allowed') { throw "İşlem tamamlanamadı ($result)." }
            for ($i=0; $i -lt 20 -and $device.State -ne $desired; $i++) { Start-Sleep -Milliseconds 100 }
        }
        $name = $kind
        $state = $device.State
    }
    if ($Action -ne 'check' -and $state.ToString() -ne $Action) { throw "$name istenen duruma geçmedi ($state)." }
    if ($state -eq 'On') { "$name açık." } elseif ($state -eq 'Off') { "$name kapalı." } else { "$name ($state)." }
} catch {
    Write-Output $_.Exception.GetBaseException().Message
    exit 1
}
