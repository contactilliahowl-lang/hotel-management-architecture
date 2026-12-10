namespace HotelManagement.WebApi;

internal static class HomePage
{
    public const string Html = """
        <html lang="uk"><meta charset="utf-8"><title>Hotel Management API</title>
        <body style="font-family:sans-serif;max-width:720px;margin:2rem auto">
        <h1>Hotel Management API працює</h1>
        <p>Clean Architecture + DDD. Bounded contexts: <b>Reservations</b> та <b>Guest Registry</b>.</p>
        <ul>
          <li><a href="/rooms">GET /rooms</a> - кімнати з бронюваннями</li>
          <li><a href="/guests">GET /guests</a> - зареєстровані гості</li>
          <li>GET /rooms/available?checkIn=YYYY-MM-DD&amp;checkOut=YYYY-MM-DD&amp;guests=2</li>
        </ul>
        <p><a href="/swagger">Swagger UI</a></p>
        <p>Повний сценарій: <code>./demo.ps1</code> у другому терміналі.</p>
        </body></html>
        """;
}
