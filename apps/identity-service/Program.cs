using Oasis.IdentityService.App;

var app = new IdentityServiceApp();
await app.Initialize(args);
app.Serve();
