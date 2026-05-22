// PM2 process definition for the DClutter API (self-contained .NET 9 build).
//
// Deploy:
//   pm2 start /home/opc/dcapi/ecosystem.config.js
//   pm2 save
//
// The app is a self-contained linux-arm64 binary, so no .NET runtime is
// required on the server. It listens on 127.0.0.1:5000 and is reached
// through the nginx /api/ reverse proxy (see deploy/nginx-api.conf).
module.exports = {
  apps: [
    {
      name: 'dcapi',
      script: '/home/opc/dcapi/DClutterAPI',
      cwd: '/home/opc/dcapi',
      interpreter: 'none',
      instances: 1,
      autorestart: true,
      max_restarts: 10,
      env: {
        ASPNETCORE_ENVIRONMENT: 'Production',
        ASPNETCORE_URLS: 'http://127.0.0.1:5000',
        DOTNET_CLI_TELEMETRY_OPTOUT: '1'
      }
    }
  ]
};
