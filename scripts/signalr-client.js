const signalR = require("@microsoft/signalr");

const token = process.env.GUINCHEI_TOKEN || process.argv[2];
const rideId = process.env.GUINCHEI_RIDE_ID || process.argv[3] || null;
const hubUrl = process.env.GUINCHEI_HUB_URL || "http://localhost:8080/hubs/ride";
const role = (process.env.GUINCHEI_ROLE || process.argv[4] || "").toLowerCase();

if (!token) {
  console.error("Uso: node scripts/signalr-client.js <JWT_TOKEN> [RIDE_ID] [driver|rider]");
  process.exit(1);
}

function logEvent(name, payload) {
  const now = new Date().toISOString();
  console.log(`[${now}] ${name}: ${JSON.stringify(payload)}`);
}

const connection = new signalR.HubConnectionBuilder()
  .withUrl(hubUrl, {
    accessTokenFactory: () => token,
  })
  .withAutomaticReconnect()
  .configureLogging(signalR.LogLevel.Information)
  .build();

connection.on("RideCreated", (payload) => logEvent("RideCreated", payload));
connection.on("RideOffered", (payload) => logEvent("RideOffered", payload));
connection.on("RideAccepted", (payload) => logEvent("RideAccepted", payload));
connection.on("RideStatusChanged", (payload) => logEvent("RideStatusChanged", payload));
connection.on("RideCanceled", (payload) => logEvent("RideCanceled", payload));
connection.on("RideExpired", (payload) => logEvent("RideExpired", payload));

connection.onreconnecting((error) => {
  console.warn("Reconectando ao hub...", error ? error.message : "");
});

connection.onreconnected((connectionId) => {
  console.log(`Reconectado. connectionId=${connectionId}`);
});

connection.onclose((error) => {
  console.error("Conexao encerrada.", error ? error.message : "");
});

(async () => {
  try {
    await connection.start();
    console.log(`Conectado ao hub ${hubUrl}`);

    if (role === "driver") {
      await connection.invoke("JoinDriverGroup");
      console.log("Entrou no grupo do motorista.");
    }

    if (role === "rider") {
      await connection.invoke("JoinRiderGroup");
      console.log("Entrou no grupo do rider.");
    }

    if (rideId) {
      await connection.invoke("JoinRideGroup", rideId);
      console.log(`Entrou no grupo da corrida ${rideId}.`);
    }

    console.log("Aguardando eventos... Ctrl+C para sair.");
  } catch (error) {
    console.error("Falha ao conectar no hub:", error && error.message ? error.message : error);
    process.exit(1);
  }
})();