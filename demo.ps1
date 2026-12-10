# Демо-сценарій API. Спочатку запустіть run.ps1. -StepByStep додає паузи.
param([string]$BaseUrl = 'http://localhost:5080', [switch]$StepByStep)
$ErrorActionPreference = 'Stop'
function Next-Step { if ($StepByStep) { Read-Host 'Enter - наступний крок' | Out-Null } }
function Send($Method, $Path, $Body) {
    try {
        $request = @{ Uri = "$BaseUrl$Path"; Method = $Method; ContentType = 'application/json; charset=utf-8' }
        # байти передаємо напряму, інакше PowerShell 5.1 перетворить їх на object[]
        if ($Body) { $request.Body = [System.Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json)) }
        Invoke-RestMethod @request
    } catch {
        $message = $_.ErrorDetails.Message
        if (-not $message -and $_.Exception.Response) {
            $reader = [System.IO.StreamReader]::new($_.Exception.Response.GetResponseStream(), [System.Text.Encoding]::UTF8)
            $message = $reader.ReadToEnd()
        }
        $status = [int]$_.Exception.Response.StatusCode
        try { $problem = $message | ConvertFrom-Json } catch { $problem = $null }
        if ($problem.errors) {
            Write-Host "HTTP ${status}: $($problem.title)" -ForegroundColor Yellow
            foreach ($field in $problem.errors.PSObject.Properties) {
                Write-Host "  $($field.Name): $($field.Value -join '; ')" -ForegroundColor Yellow
            }
        } elseif ($problem.detail) {
            Write-Host "HTTP ${status}: $($problem.title) $($problem.detail)" -ForegroundColor Yellow
        } else {
            Write-Host "HTTP ${status}: $message" -ForegroundColor Yellow
        }
    }
}
$checkIn = (Get-Date).AddDays(7).ToString('yyyy-MM-dd')
$checkOut = (Get-Date).AddDays(10).ToString('yyyy-MM-dd')
Write-Host "1. Guest Registry: реєструємо гостя" -ForegroundColor Cyan
$guest = Send Post '/guests' @{ firstName = 'Іван'; lastName = 'Петренко'; email = "ivan.$([guid]::NewGuid().ToString('N').Substring(0,6))@example.com"; phone = '+380671234567' }
$guest | ConvertTo-Json
Next-Step
Write-Host "2. Reservations: вільні кімнати з $checkIn по $checkOut для 2 гостей" -ForegroundColor Cyan
$available = @(Send Get "/rooms/available?checkIn=$checkIn&checkOut=$checkOut&guests=2" | ForEach-Object { $_ })
$available | Format-Table number, type, capacity, pricePerNight, totalPrice
Next-Step
if ($available.Count -lt 2) { Write-Host 'Потрібні дві вільні кімнати (для кроку перенесення) - запустіть із новими датами.'; exit }
$room = $available[0]
Write-Host "3. Бронюємо кімнату $($room.number): успіх" -ForegroundColor Cyan
$confirmation = Send Post "/rooms/$($room.id)/bookings" @{ guestId = $guest.id; checkIn = $checkIn; checkOut = $checkOut; guestsCount = 2 }
$confirmation | ConvertTo-Json -Depth 5
Next-Step
Write-Host "4. Ті самі дати ще раз: очікуємо HTTP 400 (кімната зайнята)" -ForegroundColor Cyan
Send Post "/rooms/$($room.id)/bookings" @{ guestId = $guest.id; checkIn = $checkIn; checkOut = $checkOut; guestsCount = 1 }
Next-Step
Write-Host "5. Незареєстрований гість: очікуємо HTTP 400 (перевірка через Guest Registry)" -ForegroundColor Cyan
Send Post "/rooms/$($room.id)/bookings" @{ guestId = [guid]::NewGuid(); checkIn = $checkOut; checkOut = (Get-Date).AddDays(12).ToString('yyyy-MM-dd'); guestsCount = 1 }
Next-Step
Write-Host "6. Гостей більше, ніж місць у кімнаті $($room.number): очікуємо HTTP 400 (інваріант агрегату Room)" -ForegroundColor Cyan
Send Post "/rooms/$($room.id)/bookings" @{ guestId = $guest.id; checkIn = $checkOut; checkOut = (Get-Date).AddDays(12).ToString('yyyy-MM-dd'); guestsCount = $room.capacity + 1 }
Next-Step
Write-Host "7. FluentValidation: некоректне бронювання - усі помилки однією відповіддю" -ForegroundColor Cyan
Send Post "/rooms/$($room.id)/bookings" @{ guestId = [guid]::Empty; checkIn = (Get-Date).AddDays(-3).ToString('yyyy-MM-dd'); checkOut = (Get-Date).AddDays(-5).ToString('yyyy-MM-dd'); guestsCount = 0 }
Next-Step
Write-Host "8. FluentValidation: некоректна реєстрація гостя" -ForegroundColor Cyan
Send Post '/guests' @{ firstName = ''; lastName = 'Петренко'; email = 'ivan-at-example'; phone = '12' }
Next-Step
Write-Host "9. Неіснуюча кімната: очікуємо HTTP 404" -ForegroundColor Cyan
Send Get "/rooms/$([guid]::NewGuid())"
Next-Step
Write-Host "10. Збережений стан кімнати" -ForegroundColor Cyan
(Send Get "/rooms/$($room.id)") | ConvertTo-Json -Depth 5
Next-Step
Write-Host "11. Event-Driven: повідомлення, надіслані обробниками подій GuestRegistered і RoomBooked" -ForegroundColor Cyan
(Send Get '/notifications?take=2') | Format-List trigger, to, subject, body
Next-Step
$target = $available[1]
Write-Host "12. Unit of Work: переносимо бронювання з кімнати $($room.number) у $($target.number) (дві кімнати, один Commit)" -ForegroundColor Cyan
$moved = Send Post "/rooms/$($room.id)/bookings/$($confirmation.booking.id)/move" @{ targetRoomId = $target.id }
$moved | ConvertTo-Json -Depth 5
Write-Host "Кімната $($room.number):"; (Send Get "/rooms/$($room.id)").bookings | Format-Table checkIn, checkOut, status
Write-Host "Кімната $($target.number):"; (Send Get "/rooms/$($target.id)").bookings | Format-Table checkIn, checkOut, status
Next-Step
Write-Host "13. Перенесення в ту саму кімнату: очікуємо HTTP 400" -ForegroundColor Cyan
Send Post "/rooms/$($target.id)/bookings/$($moved.booking.id)/move" @{ targetRoomId = $target.id }
Next-Step
Write-Host "14. Скасовуємо перенесене бронювання: подія BookingCancelled" -ForegroundColor Cyan
Send Post "/rooms/$($target.id)/bookings/$($moved.booking.id)/cancel" | Format-List roomNumber, checkIn, checkOut, status
(Send Get '/notifications?take=3') | Format-List trigger, to, subject
Next-Step
Write-Host "15. Статистика, зібрана з подій RoomBooked / BookingCancelled" -ForegroundColor Cyan
(Send Get '/statistics/bookings') | ConvertTo-Json
