# Надсилає HTTP-запити до запущеного API: реєстрація гостя, пошук вільних кімнат,
# успішне бронювання, відмови за бізнес-правилами, скасування та реакції на події. -StepByStep додає паузи.
param([string]$BaseUrl = 'http://localhost:5080', [switch]$StepByStep)
$ErrorActionPreference = 'Stop'
function Next-Step { if ($StepByStep) { Read-Host 'Enter - наступний крок' | Out-Null } }
function Send($Method, $Path, $Body) {
    try {
        $request = @{ Uri = "$BaseUrl$Path"; Method = $Method; ContentType = 'application/json; charset=utf-8' }
        # Масив байтів передаємо напряму: інакше PowerShell 5.1 розгорне його в object[].
        if ($Body) { $request.Body = [System.Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json)) }
        Invoke-RestMethod @request
    } catch {
        $message = $_.ErrorDetails.Message
        if (-not $message -and $_.Exception.Response) {
            $reader = [System.IO.StreamReader]::new($_.Exception.Response.GetResponseStream(), [System.Text.Encoding]::UTF8)
            $message = $reader.ReadToEnd()
        }
        try { $message = ($message | ConvertFrom-Json).error } catch { }
        Write-Host "HTTP $([int]$_.Exception.Response.StatusCode): $message" -ForegroundColor Yellow
    }
}
$checkIn = (Get-Date).AddDays(7).ToString('yyyy-MM-dd')
$checkOut = (Get-Date).AddDays(10).ToString('yyyy-MM-dd')

Write-Host "1. Guest Registry: реєструємо гостя" -ForegroundColor Cyan
$guest = Send Post '/guests' @{ firstName = 'Іван'; lastName = 'Петренко'; email = "ivan.$([guid]::NewGuid().ToString('N').Substring(0,6))@example.com"; phone = '+380671234567' }
$guest | ConvertTo-Json
Next-Step
Write-Host "2. Reservations: вільні кімнати з $checkIn по $checkOut для 2 гостей" -ForegroundColor Cyan
$available = Send Get "/rooms/available?checkIn=$checkIn&checkOut=$checkOut&guests=2"
$available | Format-Table number, type, capacity, pricePerNight, totalPrice
Next-Step
if (-not $available) { Write-Host 'Немає вільних кімнат - запустіть із новими датами.'; exit }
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
Write-Host "6. Забагато гостей: очікуємо HTTP 400 (місткість)" -ForegroundColor Cyan
Send Post "/rooms/$($room.id)/bookings" @{ guestId = $guest.id; checkIn = $checkOut; checkOut = (Get-Date).AddDays(12).ToString('yyyy-MM-dd'); guestsCount = 10 }
Next-Step
Write-Host "7. Неіснуюча кімната: очікуємо HTTP 404" -ForegroundColor Cyan
Send Get "/rooms/$([guid]::NewGuid())"
Next-Step
Write-Host "8. Збережений стан кімнати" -ForegroundColor Cyan
(Send Get "/rooms/$($room.id)") | ConvertTo-Json -Depth 5
Next-Step
Write-Host "9. Event-Driven: повідомлення, надіслані обробниками подій GuestRegistered і RoomBooked" -ForegroundColor Cyan
(Send Get '/notifications?take=2') | Format-List trigger, to, subject, body
Next-Step
Write-Host "10. Скасовуємо бронювання: подія BookingCancelled" -ForegroundColor Cyan
(Send Post "/rooms/$($room.id)/bookings/$($confirmation.booking.id)/cancel").bookings | Format-Table checkIn, checkOut, status
(Send Get '/notifications?take=1') | Format-List trigger, to, subject
Next-Step
Write-Host "11. Статистика, зібрана з подій RoomBooked / BookingCancelled" -ForegroundColor Cyan
(Send Get '/statistics/bookings') | ConvertTo-Json
