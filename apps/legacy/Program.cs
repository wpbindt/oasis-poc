using Oasis.Legacy.App;

var app = new LegacyApp();
await app.Initialize(args);
app.Serve();
