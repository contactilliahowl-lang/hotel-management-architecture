namespace HotelManagement.WebApi;

internal static class HomePage
{
    public const string Html = """
        <html lang="uk"><meta charset="utf-8"><title>Hotel Management API</title>
        <body style="font-family:sans-serif;max-width:720px;margin:2rem auto">
        <h1>Hotel Management API працює</h1>
        <p>Clean Architecture + DDD. Bounded contexts: <b>Reservations</b> та <b>Guest Registry</b>.<br>Event-Driven: RoomBooked, BookingCancelled, GuestRegistered.</p>
        <ul>
          <li><a href="/rooms">GET /rooms</a> - список кімнат (бронювання - у картці GET /rooms/{id})</li>
          <li><a href="/guests">GET /guests</a> - зареєстровані гості</li>
          <li>GET /rooms/available?checkIn=YYYY-MM-DD&amp;checkOut=YYYY-MM-DD&amp;guests=2</li>
          <li><a href="/notifications">GET /notifications</a> - повідомлення, надіслані обробниками подій</li>
          <li><a href="/statistics/bookings">GET /statistics/bookings</a> - статистика, зібрана з подій</li>
        </ul>
        <p><a href="/swagger">Swagger UI</a></p>
        <p>Повний сценарій: <code>./demo.ps1</code> у другому терміналі.</p>
        </body></html>
        """;
}
