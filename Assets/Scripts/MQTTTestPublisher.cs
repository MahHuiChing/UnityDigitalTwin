using UnityEngine;
using System;
using System.Threading.Tasks;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Client.Options;

public class MQTTTestPublisher : MonoBehaviour
{
    public string mqttServer = "127.0.0.1";
    public int mqttPort = 1883;
    public string topicRoomUpdate = "hotel/room/update";

    private IMqttClient client;
    private IMqttClientOptions options;

    async void Start()
    {
        var factory = new MqttFactory();
        client = factory.CreateMqttClient();

        options = new MqttClientOptionsBuilder()
            .WithClientId("Publisher_" + UnityEngine.Random.Range(0, 9999))
            .WithTcpServer(mqttServer, mqttPort)
            .Build();

        await client.ConnectAsync(options);
        Debug.Log("MQTT Test Publisher connected.");
    }

    // ============================================================
    // ▶ MAIN METHOD TO PUBLISH ROOM UPDATE
    // ============================================================
    public async void PublishRoomUpdate(string roomNumber)
    {
        if (client == null || !client.IsConnected)
        {
            Debug.LogWarning("MQTT client not connected!");
            return;
        }

        // Determine room type + price
        string roomType = GetRoomType(roomNumber);
        float roomPrice = GetRoomPrice(roomType);

        // Generate guest info
        int totalGuest = UnityEngine.Random.Range(0, GetMaxGuest(roomType) + 1);
        string guestEmail = totalGuest > 0 ? GetRandomEmail() : "";
        string guestPhone = totalGuest > 0 ? GetRandomPhone() : "";

        // Generate room status
        string[] statuses = { "available", "occupied", "cleaning", "maintenance" };
        string status = statuses[UnityEngine.Random.Range(0, statuses.Length)];

        // If no guest, force status to "available"
        if (totalGuest == 0) status = "available";

        // Temperature & humidity (simulated or can use weather API)
        float temperature = UnityEngine.Random.Range(24f, 35f);
        float humidity = UnityEngine.Random.Range(40f, 90f);

        // Air Quality (PM2.5 value)
        float airQuality = UnityEngine.Random.Range(10f, 300f);
        bool smokeAlarm = airQuality > 150f;

        // Power usage
        bool mainPower = UnityEngine.Random.value > 0.4f;
        float energy = mainPower ? UnityEngine.Random.Range(0.001f, 0.005f) : 0;
        bool energyAlert = energy > 0.003;

        // Water usage (always active)
        float water = UnityEngine.Random.Range(0.1f, 1.0f);
        bool waterAlert = water > 1;

        // Amenities list
        string[] amenities = GetAmenities();

        // Check-in / Check-out
        string checkIn = "3:00 PM";
        string checkOut = "12:00 PM";

        // Build final JSON data
        RoomData data = new RoomData()
        {
            room = roomNumber,
            roomType = roomType,
            roomPrice = roomPrice,
            status = status,

            totalGuest = totalGuest,
            guestEmail = guestEmail,
            guestPhone = guestPhone,

            temperature = temperature,
            humidity = humidity,
            airQuality = airQuality,
            smokeAlarm = smokeAlarm,

            mainPower = mainPower,
            energyUsed = energy,
            energyAlert = energyAlert,

            waterUsed = water,
            waterAlert = waterAlert,

            amenities = amenities,

            checkInTime = checkIn,
            checkOutTime = checkOut
        };

        string json = JsonUtility.ToJson(data);

        var message = new MqttApplicationMessageBuilder()
            .WithTopic(topicRoomUpdate)
            .WithPayload(json)
            .WithExactlyOnceQoS()
            .Build();

        await client.PublishAsync(message);
        Debug.Log("Published MQTT message:\n" + json);
    }

    // ============================================================
    // ROOM LOGIC FUNCTIONS
    // ============================================================

    string GetRoomType(string roomNumber)
    {
        int lastTwo = int.Parse(roomNumber.Substring(roomNumber.Length - 2));

        if (lastTwo == 1) return "Executive Suite";
        if (lastTwo == 2 || lastTwo == 3) return "Premier Suite";
        if (lastTwo >= 4 && lastTwo <= 8) return "Club Suite";
        return "Grand Premier";
    }

    float GetRoomPrice(string roomType)
    {
        switch (roomType)
        {
            case "Executive Suite": return 880f;
            case "Premier Suite": return 720f;
            case "Club Suite": return 540f;
            case "Grand Premier": return 450f;
        }
        return 0;
    }

    int GetMaxGuest(string roomType)
    {
        switch (roomType)
        {
            case "Executive Suite": return 5;
            case "Premier Suite": return 4;
            case "Club Suite": return 3;
            case "Grand Premier": return 2;
        }
        return 1;
    }

    string GetRandomEmail()
    {
        string[] domains = { "gmail.com", "hotmail.com", "yahoo.com" };
        string name = "guest" + UnityEngine.Random.Range(1000, 9999);
        return $"{name}@{domains[UnityEngine.Random.Range(0, domains.Length)]}";
    }

    string GetRandomPhone()
    {
        return "01" + UnityEngine.Random.Range(1, 10) + UnityEngine.Random.Range(1000000, 9999999);
    }

    string[] GetAmenities()
    {
        return new string[]
        {
            "Satellite TV Programmes (Astro)",
            "In-house Video",
            "In-house Radio",
            "Telephone IDD Access",
            "Weighing Scale",
            "Medklinn ionizer",
            "Tea & Coffee Maker",
            "Kettle",
            "Nespresso Machine",
            "Safe-deposit Box",
            "Bathroom: Long Bath & Standing Shower",
            "Iron & Ironing Board",
            "42 inch Plasma TV",
            "Complimentary Newspaper",
            "Complimentary WiFi Service",
            "Mini Fridge",
            "Hair Dryer",
            "Complimentary Toiletries"
        };
    }

    // ============================================================
    // DATA CLASS (JSON)
    // ============================================================

    [Serializable]
    public class RoomData
    {
        public string room;
        public string roomType;
        public float roomPrice;
        public string status;

        public int totalGuest;
        public string guestEmail;
        public string guestPhone;

        public float temperature;
        public float humidity;
        public float airQuality;
        public bool smokeAlarm;

        public bool mainPower;
        public float energyUsed;
        public bool energyAlert;

        public float waterUsed;
        public bool waterAlert;

        public string[] amenities;

        public string checkInTime;
        public string checkOutTime;
    }
}
