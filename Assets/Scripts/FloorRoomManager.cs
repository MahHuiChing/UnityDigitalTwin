using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.Threading.Tasks;
using System.Globalization;
using UnityEngine.Networking;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Client.Options;
using MQTTnet.Client.Subscribing;

/// </summary>
public class FloorRoomManager : MonoBehaviour
{
    // =======================
    // MQTT SETTINGS
    // =======================
    [Header("MQTT Settings")]
    public string mqttServer = "127.0.0.1";
    public int mqttPort = 1883;
    public string topicRoomUpdate = "hotel/room/update";

    private IMqttClient client;
    private IMqttClientOptions options;

    // =======================
    // WEATHER API SETTINGS (for Genting)
    // =======================
    [Header("Weather API (Genting)")]
    [Tooltip("Full URL to weather API (include api key & any query params).")]
    public string weatherApiUrl = "";
    [Tooltip("Poll interval in seconds for fetching weather/temperature")]
    public float weatherPollInterval = 300f; // 5 minutes
    [HideInInspector] public float externalTemperature = 0f; // Celsius

    // =======================
    // ROOM DATA CLASSES
    // =======================
    [Serializable]
    public class Guest { public string name; public string contact; }

    public enum RoomType { ExecutiveSuite, PremierSuite, ClubSuite, GrandPremier }

    [Serializable]
    public class RoomData
    {
        public string roomNumber;
        public RoomType roomType;
        public int totalGuests;
        public float roomPrice;
        public Guest guest;
        public string status;
        public string checkIn;
        public string checkOut;
        public float energyConsumption;
        public float waterConsumption;
        public bool mainPower;
        public float humidity;
        public float temperature; // local sensor
        public string[] amenities;
        public bool doorOpen;


        // Alarm (Boolean only now)
        // Alerts
        public bool smokeAlarm;
        public bool energyAlert;
        public bool waterAlert;
    }

    [Serializable]
    public class RoomPanel
    {
        public GameObject panelObject;
        public string panelRoomNumber;

        [HideInInspector] public Image panelBackground;
        [HideInInspector] public RoomData roomData;

        public void Init()
        {
            if (panelObject != null)
                panelBackground = panelObject.GetComponent<Image>();
        }
    }

    [Serializable]
    public class Floor
    {
        public string floorName;
        public List<RoomPanel> roomPanels;
    }

    [Header("Floors")]
    public List<Floor> floors;

    // =======================
    // ROOM DETAIL PANEL UI
    // =======================
    [Header("Room Detail Panel")]
    public GameObject roomDetailPanel;
    public GameObject roomView3D;
    public Button closeButton;

    public TMP_Text roomNumberText;
    public TMP_Text roomTypeText;
    public TMP_Text totalGuestsText;
    public TMP_Text roomPriceText;
    public TMP_Text guestInfoText;
    public TMP_Text statusText;
    public TMP_Text checkInText;
    public TMP_Text checkOutText;
    public TMP_Text energyText;
    public TMP_Text waterText;
    public TMP_Text mainPowerText;
    public TMP_Text humidityText;
    public TMP_Text temperatureText;
    public TMP_Text amenitiesText;
    public TMP_Text doorStatusText;


    // =======================
    // SUMMARY PANEL UI
    // =======================
    [Header("Summary Panel UI")]
    public TMP_Text totalRevenueText;
    public TMP_Text totalCheckInText;
    public TMP_Text totalCheckOutText;
    public TMP_Text totalRoomsText;
    public TMP_Text occupancyText;
    public TMP_Text totalEnergyText;
    public TMP_Text totalWaterText;
    public TMP_Text abnormalRoomListText;

    private string[] possibleStatuses = { "occupied", "available", "cleaning", "maintenance" };
    public RoomPanel currentRoomPanel;

    // thresholds
    private const float ENERGY_ALERT_THRESHOLD = 10.0f; 
    private const float WATER_ALERT_THRESHOLD = 10.0f;

    // =======================
    // UNITY START
    // =======================
    async void Start()
    {
        CloseRoomDetail(); // Hides panel and resets selection

        if (closeButton != null)
            closeButton.onClick.AddListener(CloseRoomDetail);

        InitializeRoomData();
        UpdateSummaryPanel();

        if (!string.IsNullOrEmpty(weatherApiUrl))
            StartCoroutine(WeatherPollingCoroutine());

        StartCoroutine(ContinuousRoomDetailUpdate());

        // -----------------------------
        // Initialize history manager
        // -----------------------------
        if (historyManager == null)
            historyManager = FindObjectOfType<RoomHistoryManager>();

        await ConnectMQTT();
    }



    // =======================
    // WEATHER FETCHING
    // =======================
    IEnumerator WeatherPollingCoroutine()
    {
        // initial fetch
        yield return FetchWeatherOnce();

        // periodic fetch
        while (true)
        {
            yield return new WaitForSeconds(weatherPollInterval);
            yield return FetchWeatherOnce();
        }
    }

    IEnumerator FetchWeatherOnce()
    {
        if (string.IsNullOrEmpty(weatherApiUrl)) yield break;

        using (UnityWebRequest uwr = UnityWebRequest.Get(weatherApiUrl))
        {
            yield return uwr.SendWebRequest();

            if (uwr.result == UnityWebRequest.Result.Success)
            {
                string json = uwr.downloadHandler.text;
                WeatherResponse wr = JsonUtility.FromJson<WeatherResponse>(json);
                
                // Check if wr and current are not null
                if (wr != null && wr.current != null)
                {
                    // Set the master variable
                    externalTemperature = wr.current.temperature_2m;
                    float apiHumidity = wr.current.relative_humidity_2m;

                    // ONLY update rooms if we got a real temperature (not 0)
                    if (externalTemperature != 0)
                    {
                        foreach (var floor in floors)
                        {
                            foreach (var room in floor.roomPanels)
                            {
                                if (room.roomData != null)
                                {
                                    room.roomData.temperature = externalTemperature;
                                    room.roomData.humidity = apiHumidity; 
                                }
                            }
                        }
                        Debug.Log($"API Update Success: {externalTemperature}°C");
                    }
                }
            }
            else {
                Debug.LogWarning("Weather API failed to connect. Keeping existing values.");
            }
        }
    }

    [Serializable]
    public class WeatherResponse
    {
        // Open-Meteo returns a "current" object
        public CurrentData current;
    }

    [Serializable]
    public class CurrentData
    {
        // These variable names must match the API JSON exactly
        public float temperature_2m;
        public float relative_humidity_2m;
    }

    // =======================
    // INITIALIZE ROOMS
    // =======================
    void InitializeRoomData()
    {
        foreach (var floor in floors)
        {
            foreach (var room in floor.roomPanels)
            {
                room.Init();
                room.roomData = new RoomData();
                room.roomData.roomNumber = room.panelRoomNumber;

                // Determine room type by rule
                RoomType type = DetermineRoomTypeFromRoomNumber(room.roomData.roomNumber);
                room.roomData.roomType = type;

                // Set room price and max guests
                room.roomData.roomPrice = GetRoomPrice(type);
                int maxGuests = GetMaxGuests(type);

                // Randomize initial status but keep it sensible
                string status = possibleStatuses[UnityEngine.Random.Range(0, possibleStatuses.Length)];
                room.roomData.status = status;

                // If available or maintenance then no guests
                if (status.Equals("available", StringComparison.OrdinalIgnoreCase) ||
                    status.Equals("cleaning", StringComparison.OrdinalIgnoreCase) ||
                    status.Equals("maintenance", StringComparison.OrdinalIgnoreCase))
                {
                    room.roomData.totalGuests = 0;
                    room.roomData.roomPrice = 0f;
                    room.roomData.guest = new Guest() { name = "", contact = "" };
                    room.roomData.checkIn = "";
                    room.roomData.checkOut = "";
                    room.roomData.energyConsumption = 0f;
                    room.roomData.waterConsumption = 0f;
                }
                else
                {
                    // occupied initial sample
                    room.roomData.totalGuests = UnityEngine.Random.Range(1, maxGuests + 1);
                    room.roomData.roomPrice = GetRoomPrice(type);
                    room.roomData.guest = new Guest()
                    {
                        name = "Guest " + UnityEngine.Random.Range(1, 1000),
                        contact = GetRandomEmail()
                    };
                    DateTime today = DateTime.Today;
                    room.roomData.checkIn = today.AddHours(15).ToString("yyyy-MM-dd HH:mm"); // 3pm
                    room.roomData.checkOut = today.AddDays(1).AddHours(12).ToString("yyyy-MM-dd HH:mm"); // 12pm next day
                    room.roomData.energyConsumption = UnityEngine.Random.Range(0.001f, 0.005f);
                    room.roomData.waterConsumption = UnityEngine.Random.Range(0.1f, 2.0f);
                }

                room.roomData.mainPower = UnityEngine.Random.value > 0.1f;
                room.roomData.temperature = UnityEngine.Random.Range(15f, 35f);
                room.roomData.humidity = UnityEngine.Random.Range(30f, 70f);
                room.roomData.amenities = GetAmenitiesList();

                room.roomData.energyAlert = room.roomData.energyConsumption > ENERGY_ALERT_THRESHOLD;
                room.roomData.waterAlert = room.roomData.waterConsumption > WATER_ALERT_THRESHOLD;

                UpdateRoomColor(room);

                // Button behavior
                if (room.panelObject != null)
                {
                    Button btn = room.panelObject.GetComponent<Button>();
                    if (btn == null) btn = room.panelObject.AddComponent<Button>();

                    RoomPanel capturedRoom = room;
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() =>
                    {
                        currentRoomPanel = capturedRoom;
                        ShowRoomDetail(capturedRoom);
                    });
                }
            }
        }
    }

    // =======================
    // MQTT CONNECTION
    // =======================
    async Task ConnectMQTT()
    {
        var factory = new MqttFactory();
        client = factory.CreateMqttClient();

        options = new MqttClientOptionsBuilder()
            .WithClientId(Guid.NewGuid().ToString())
            .WithTcpServer(mqttServer, mqttPort)
            .Build();

        client.UseApplicationMessageReceivedHandler(e =>
        {
            string json = Encoding.UTF8.GetString(e.ApplicationMessage.Payload);
            try
            {
                MQTTRoomUpdate data = JsonUtility.FromJson<MQTTRoomUpdate>(json);
                UnityMainThreadDispatcher.Enqueue(() => ApplyMQTTToRoom(data));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Invalid MQTT JSON: " + json + "  Exception: " + ex.Message);
            }
        });

        try
        {
            await client.ConnectAsync(options);
            await client.SubscribeAsync(new MqttClientSubscribeOptionsBuilder()
                .WithTopicFilter(topicRoomUpdate)
                .Build());

            Debug.Log("Subscribed to MQTT topic: " + topicRoomUpdate);
        }
        catch (Exception ex)
        {
            Debug.LogError("MQTT connect/subscribe failed: " + ex.Message);
        }
    }

    [Serializable]
    public class MQTTRoomUpdate
    {
        public string room;
        public string status;
        public bool mainPower;
        public float temperature;
        public float humidity;
        public string checkIn;
        public string checkOut;
        public float roomPrice;
        public string guestName;
        public string guestContact;
        public int totalGuests;
        public int totalGuest; 
        public float energyConsumption; 
        public float energyUsed; 
        public float waterConsumption;
        public float waterUsed;
    }

    // =======================
    // APPLY MQTT DATA TO ROOM
    // =======================
    void ApplyMQTTToRoom(MQTTRoomUpdate data)
    {
        if (data == null || string.IsNullOrEmpty(data.room)) return;

        foreach (var floor in floors)
        {
            foreach (var room in floor.roomPanels)
            {
                if (room.roomData.roomNumber != data.room) continue;

                if (!string.IsNullOrEmpty(data.status) && !IsStatusValid(data.status))
                {
                    Debug.LogWarning($"MQTT update for room {data.room} contains invalid status '{data.status}'. Update ignored.");
                    return;
                }

                RoomType derivedType = DetermineRoomTypeFromRoomNumber(room.roomData.roomNumber);
                room.roomData.roomType = derivedType;
                room.roomData.roomPrice = GetRoomPrice(derivedType);

                if (!string.IsNullOrEmpty(data.status))
                    room.roomData.status = data.status;

                room.roomData.mainPower = data.mainPower;
                room.roomData.humidity = data.humidity;
                if (data.temperature != 0f)
                    room.roomData.temperature = data.temperature;

                float incomingEnergy = !Mathf.Approximately(data.energyConsumption, 0f) ? data.energyConsumption : data.energyUsed;
                if (data.mainPower)
                {
                    if (!Mathf.Approximately(incomingEnergy, 0f))
                        room.roomData.energyConsumption = incomingEnergy;
                }

                float incomingWater = !Mathf.Approximately(data.waterConsumption, 0f) ? data.waterConsumption : data.waterUsed;
                if (!Mathf.Approximately(incomingWater, 0f))
                    room.roomData.waterConsumption = incomingWater;

                room.roomData.energyAlert = room.roomData.energyConsumption > ENERGY_ALERT_THRESHOLD;
                room.roomData.waterAlert = room.roomData.waterConsumption > WATER_ALERT_THRESHOLD;

                if (room.roomData.status.Equals("available", StringComparison.OrdinalIgnoreCase) ||
                    room.roomData.status.Equals("maintenance", StringComparison.OrdinalIgnoreCase))
                {
                    room.roomData.totalGuests = 0;
                    room.roomData.guest = new Guest() { name = "", contact = "" };
                    room.roomData.checkIn = "";
                    room.roomData.checkOut = "";
                    room.roomData.roomPrice = 0f;
                }
                else
                {
                    if (data.totalGuests > 0)
                        room.roomData.totalGuests = data.totalGuests;
                    else if (data.totalGuest > 0)
                        room.roomData.totalGuests = data.totalGuest;
                    else
                        room.roomData.totalGuests = string.IsNullOrEmpty(data.guestName) ? 0 : 1;

                    room.roomData.guest = new Guest() { name = data.guestName ?? "", contact = data.guestContact ?? "" };
                    room.roomData.checkIn = TryParseAndFormatDate(data.checkIn);
                    room.roomData.checkOut = TryParseAndFormatDate(data.checkOut);

                    if (data.roomPrice > 0f)
                        room.roomData.roomPrice = data.roomPrice;
                }

                UpdateRoomColor(room);

                if (currentRoomPanel != null && currentRoomPanel == room)
                    RefreshRoomDetail(room);

                UpdateSummaryPanel();
                ExportDataToCSV();
                return;
            }
        }
    }

    string TryParseAndFormatDate(string dateStr)
    {
        if (string.IsNullOrEmpty(dateStr)) return "";
        if (DateTime.TryParse(dateStr, null, DateTimeStyles.RoundtripKind, out DateTime dt))
            return dt.ToString("yyyy-MM-dd HH:mm");
        if (DateTime.TryParse(dateStr, out dt))
            return dt.ToString("yyyy-MM-dd HH:mm");
        return "";
    }

    bool IsStatusValid(string status)
    {
        if (string.IsNullOrEmpty(status)) return false;
        return Array.Exists(possibleStatuses, s => s.Equals(status, StringComparison.OrdinalIgnoreCase));
    }

    // =======================
    // UPDATE ROOM COLOR
    // =======================
    void UpdateRoomColor(RoomPanel room)
    {
        // If smoke alarm, force high-contrast red
        if (room.roomData != null && room.roomData.smokeAlarm)
        {
            Color c;
            ColorUtility.TryParseHtmlString("#ff00006d", out c); // red
            if (room.panelBackground != null)
                room.panelBackground.color = c;
            return;
        }

        Color color = Color.white;
        switch ((room.roomData?.status ?? "available").ToLower())
        {
            case "occupied": ColorUtility.TryParseHtmlString("#E6E61D", out color); break;
            case "available": ColorUtility.TryParseHtmlString("#1DE642", out color); break;
            case "cleaning": ColorUtility.TryParseHtmlString("#1D73FF", out color); break;
            case "maintenance": ColorUtility.TryParseHtmlString("#FF1D33", out color); break;
        }

        if (room.panelBackground != null)
            room.panelBackground.color = color;
    }

    public void UpdateRoomDynamicData(RoomPanel room)
    {
        if (room.roomData == null) return;

        // 1. Get current status and power state
        string state = string.IsNullOrEmpty(room.roomData.status) ? "unknown" : room.roomData.status.ToLower();
        bool power = room.roomData.mainPower;

        // 2. ONLY assign API temperature if it has been fetched (not 0)
        // This prevents rooms from resetting to 0 while the API is loading.
        if (externalTemperature != 0)
        {
            room.roomData.temperature = externalTemperature;
        }

        // 3. ENERGY & WATER LOGIC
        float energy = 0f;
        float water = 0f;

        switch (state)
        {
            case "available":
                energy = power ? UnityEngine.Random.Range(0.0f, 2.0f) : 0f;
                water = 0f;
                break;
            case "cleaning":
                energy = power ? UnityEngine.Random.Range(0.5f, 5.0f) : 0f;
                water = UnityEngine.Random.Range(2f, 12f);
                break;
            case "maintenance":
                energy = power ? UnityEngine.Random.Range(1.0f, 15f) : 0f;
                water = UnityEngine.Random.Range(0f, 5f);
                break;
            case "occupied":
                energy = power ? UnityEngine.Random.Range(1.0f, 18.0f) : 0f;
                water = UnityEngine.Random.Range(2f, 25f);
                break;
            default:
                energy = power ? UnityEngine.Random.Range(0f, 1.0f) : 0f;
                water = UnityEngine.Random.Range(0f, 1f);
                break;
        }

        // 4. Update Consumption and Alerts
        room.roomData.energyConsumption = energy;
        room.roomData.waterConsumption = water;
        room.roomData.energyAlert = energy > ENERGY_ALERT_THRESHOLD;
        room.roomData.waterAlert = water > WATER_ALERT_THRESHOLD;

        // 5. SMOKE ALARM 
        if (SmokeAlarmManager.Instance != null)
        {
            // Smoke risk depends on the current temperature
            bool fire = SmokeAlarmManager.Instance.CheckSmokeRisk(room.roomData.roomNumber, room.roomData.temperature);
            room.roomData.smokeAlarm = fire;
            UpdateRoomColor(room);
        }

        // 6. LOG HISTORY
        if (historyManager != null)
            historyManager.LogRoom(room);
    }



    // =======================
    // SHOW ROOM DETAIL PANEL
    // =======================
    private void ShowRoomDetail(RoomPanel room)
    {
        if (roomDetailPanel != null)
            roomDetailPanel.SetActive(true);

        if (roomView3D != null)
        {
            roomView3D.SetActive(true);

            // Setup LightSwitch
            LightSwitch ls = roomView3D.GetComponentInChildren<LightSwitch>();
            if (ls != null)
            {
                ls.SetupSwitch(room.roomData.roomNumber);
            }

            // Setup SlidingDoor
            SlidingDoor door = roomView3D.GetComponentInChildren<SlidingDoor>();
            if (door != null)
            {
                door.roomNumber = room.roomData.roomNumber;
                door.floorRoomManager = this;
                door.SyncFromRoomData(); // ensures the door matches roomData.doorOpen
            }
        }

        if (room.roomData == null) return;

        currentRoomPanel = room;
        RoomData data = room.roomData;

        // Static fields
        roomNumberText.text = data.roomNumber;
        roomTypeText.text = $"Room Type: {FormatRoomType(data.roomType)}";
        roomPriceText.text = $"Room Price: ${data.roomPrice}";
        amenitiesText.text = $"Amenities: {(data.amenities != null ? string.Join(", ", data.amenities) : "-")}";

        // Guest static fields
        guestInfoText.text = string.IsNullOrEmpty(data.guest?.name) ? "-" : $"Guest: {data.guest.name}\nContact: {data.guest.contact}";
        checkInText.text = string.IsNullOrEmpty(data.checkIn) ? "-" : $"Check-In: {data.checkIn}";
        checkOutText.text = string.IsNullOrEmpty(data.checkOut) ? "-" : $"Check-Out: {data.checkOut}";

        RefreshRoomDetail(room); // Update dynamic fields immediately
    }

    public void RefreshRoomDetail(RoomPanel room)
    {
        if (room == null || room.roomData == null) return;

        RoomData data = room.roomData;

        // Safely get status
        string status = string.IsNullOrEmpty(data.status) ? "unknown" : data.status.ToLower();

        // Total Guests
        if (totalGuestsText != null)
            totalGuestsText.text = $"Total Guests: {(status == "available" || status == "cleaning" || status == "maintenance" ? 0 : data.totalGuests)}";

        // Energy Consumption
        if (energyText != null)
            energyText.text = $"Energy Consumption: {data.energyConsumption:F1} kWh";

        // Water Consumption
        if (waterText != null)
            waterText.text = $"Water Consumption: {data.waterConsumption:F1} ML";

        // Humidity
        if (humidityText != null)
            humidityText.text = $"Humidity: {data.humidity:F1} %";

        // Main Power
        if (mainPowerText != null)
            mainPowerText.text = $"Main Power: {(data.mainPower ? "ON" : "OFF")}";

        // Status
        if (statusText != null)
            statusText.text = $"Status: {status}";

        // Door Status
        if (doorStatusText != null)
            doorStatusText.text = $"Door: {(data.doorOpen ? "OPEN" : "CLOSED")}";

        // Temperature
        if (temperatureText != null)
        temperatureText.text = $"Temperature: {data.temperature:F1} °C";

        // Guest Info
        if (guestInfoText != null)
        {
            string guestName = string.IsNullOrEmpty(data.guest?.name) ? "-" : data.guest.name;
            string guestContact = string.IsNullOrEmpty(data.guest?.contact) ? "-" : data.guest.contact;
            guestInfoText.text = $"Guest: {guestName}\nContact: {guestContact}";
        }

        // Check-In / Check-Out
        if (checkInText != null)
            checkInText.text = string.IsNullOrEmpty(data.checkIn) ? "Check-In: -" : $"Check-In: {data.checkIn}";
        if (checkOutText != null)
            checkOutText.text = string.IsNullOrEmpty(data.checkOut) ? "Check-Out: -" : $"Check-Out: {data.checkOut}";

        // Amenities
        if (amenitiesText != null)
            amenitiesText.text = $"Amenities: {(data.amenities != null && data.amenities.Length > 0 ? string.Join(", ", data.amenities) : "-")}";
    }


    public void CloseRoomDetail()
    {
        if (roomDetailPanel != null)
            roomDetailPanel.SetActive(false);

        currentRoomPanel = null;
    }

    // =======================
    // CONTINUOUS UPDATE COROUTINE
    // =======================
    IEnumerator ContinuousRoomDetailUpdate()
    {
        while (true)
        {
            // Update dynamic data for all rooms
            foreach (var floor in floors)
            {
                foreach (var room in floor.roomPanels)
                {
                    UpdateRoomDynamicData(room);
                }
            }

            // Refresh the currently selected room panel
            if (currentRoomPanel != null && roomDetailPanel != null && roomDetailPanel.activeSelf)
            {
                RefreshRoomDetail(currentRoomPanel);
            }

            // Refresh summary panel dynamically
            UpdateSummaryPanel();

            yield return new WaitForSeconds(0.2f); // update every 0.2s
        }
    }

    // =======================
    // UPDATE SUMMARY PANEL
    // =======================
    public void UpdateSummaryPanel()
    {
        int totalRooms = 0;
        int totalOccupied = 0;
        int totalCheckInToday = 0;
        int totalCheckOutToday = 0;
        float totalRevenue = 0f;
        float totalEnergy = 0f;
        float totalWater = 0f;

        StringBuilder abnormalList = new StringBuilder();
        DateTime today = DateTime.Today;

        foreach (var floor in floors)
        {
            foreach (var room in floor.roomPanels)
            {
                totalRooms++;

                if (room.roomData != null)
                {
                    string status = room.roomData.status.ToLower();

                    // Revenue
                    float roomRevenue = status == "occupied" ? room.roomData.roomPrice : 0f;
                    totalRevenue += roomRevenue;

                    // Occupied rooms
                    if (status == "occupied")
                    {
                        totalOccupied++;
                    }

                    // Count check-ins today
                    if (DateTime.TryParse(room.roomData.checkIn, out DateTime checkInDate) &&
                        checkInDate.Date == today)
                    {
                        totalCheckInToday++;
                    }

                    // Count check-outs today
                    if (DateTime.TryParse(room.roomData.checkOut, out DateTime checkOutDate) &&
                        checkOutDate.Date == today)
                    {
                        totalCheckOutToday++;
                    }

                    // Energy & Water
                    totalEnergy += room.roomData.energyConsumption;
                    totalWater += room.roomData.waterConsumption;

                    // Abnormal rooms
                    bool abnormal = room.roomData.energyAlert || room.roomData.waterAlert;
                    if (abnormal)
                    {
                        abnormalList.AppendLine(
                            $"{room.roomData.roomNumber}  -  " +
                            $"{(room.roomData.energyAlert ? "[Energy High] " : "")}" +
                            $"{(room.roomData.waterAlert ? "[Water High] " : "")}"
                        );
                    }
                }
            }
        }

        float occupancyRate = totalRooms > 0 ? (float)totalOccupied / totalRooms * 100f : 0f;

        if (totalRevenueText != null) totalRevenueText.text = "$" + totalRevenue.ToString("0");
        if (totalCheckInText != null) totalCheckInText.text = totalCheckInToday.ToString();
        if (totalCheckOutText != null) totalCheckOutText.text = totalCheckOutToday.ToString();
        if (totalRoomsText != null) totalRoomsText.text = totalRooms.ToString();
        if (occupancyText != null) occupancyText.text = occupancyRate.ToString("0") + "%";
        if (totalEnergyText != null) totalEnergyText.text = totalEnergy.ToString("0") + " kWh";
        if (totalWaterText != null) totalWaterText.text = totalWater.ToString("0") + " ML";

        if (abnormalRoomListText != null)
        {
            abnormalRoomListText.text = abnormalList.Length == 0 ? "No abnormal rooms detected." : abnormalList.ToString();
        }
    }



    // =======================
    // EXPORT DATA TO CSV
    // =======================
    public void ExportDataToCSV()
    {
        try
        {
            StringBuilder sb = new StringBuilder();

            // CSV Header
            sb.AppendLine("RoomNumber,Status,TotalGuests,CheckIn,CheckOut,RoomPrice,EnergyConsumption,WaterConsumption,MainPower,Temperature,Humidity,Amenities");

            double totalRevenue = 0;

            foreach (var floor in floors)
            {
                foreach (var room in floor.roomPanels)
                {
                    var data = room.roomData;
                    if (data == null) continue;

                    if (data.status.ToLower() == "occupied")
                        totalRevenue += data.roomPrice;

                    // FIX: Pull directly from the room's simulated temperature 
                    // using "F1" to match the UI's 1-decimal point display.
                    string tempStr = data.temperature.ToString("F1");

                    string amenitiesJoined = data.amenities != null ? EscapeForCsv(string.Join(" | ", data.amenities)) : "";
                    string roomNumberForExcel = EscapeForCsv("=\"" + data.roomNumber + "\"");

                    sb.AppendLine($"{roomNumberForExcel},{data.status},{data.totalGuests},{data.checkIn},{data.checkOut},{data.roomPrice},{data.energyConsumption:F2},{data.waterConsumption:F2},{data.mainPower},{tempStr},{data.humidity:F1},{amenitiesJoined}");
                }
            }

            // Summary line
            sb.AppendLine();
            sb.AppendLine($"TotalRevenue,{totalRevenue:F2},TotalCheckIn,{totalCheckInText?.text},TotalCheckOut,{totalCheckOutText?.text},TotalRooms,{totalRoomsText?.text},Occupancy,{occupancyText?.text},TotalEnergy,{totalEnergyText?.text},TotalWater,{totalWaterText?.text},Time,{DateTime.Now:yyyy-MM-dd HH:mm:ss}");

            string folder = Path.Combine(Application.persistentDataPath, "Exports");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

            string path = Path.Combine(folder, "HotelData_History.csv");

            using (var fs = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
            using (var sw = new StreamWriter(fs))
            {
                sw.Write(sb.ToString());
            }

            Debug.Log("Exported CSV to: " + path);
        }
        catch (Exception ex)
        {
            Debug.LogError("Failed to export CSV: " + ex.Message);
        }
    }

    // Escape CSV values
    string EscapeForCsv(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        if (s.Contains(",") || s.Contains("\"") || s.Contains("\n"))
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        return s;
    }


    // =======================
    // HELPERS: ROOM TYPE / PRICE / GUESTS / AMENITIES
    // =======================
    RoomType DetermineRoomTypeFromRoomNumber(string roomNumber)
    {
        if (string.IsNullOrEmpty(roomNumber) || roomNumber.Length < 2)
            return RoomType.GrandPremier;

        string lastTwoStr = roomNumber.Substring(Math.Max(0, roomNumber.Length - 2));
        if (!int.TryParse(lastTwoStr, out int lastTwo))
        {
            char c = roomNumber[roomNumber.Length - 1];
            if (!char.IsDigit(c)) return RoomType.GrandPremier;
            lastTwo = c - '0';
        }

        if (lastTwo == 1) return RoomType.ExecutiveSuite;
        if (lastTwo == 2 || lastTwo == 3) return RoomType.PremierSuite;
        if (lastTwo >= 4 && lastTwo <= 8) return RoomType.ClubSuite;
        return RoomType.GrandPremier;
    }

    float GetRoomPrice(RoomType type)
    {
        switch (type)
        {
            case RoomType.ExecutiveSuite: return 880f;
            case RoomType.PremierSuite: return 720f;
            case RoomType.ClubSuite: return 540f;
            case RoomType.GrandPremier: return 450f;
        }
        return 0f;
    }

    int GetMaxGuests(RoomType type)
    {
        switch (type)
        {
            case RoomType.ExecutiveSuite: return 5;
            case RoomType.PremierSuite: return 4;
            case RoomType.ClubSuite: return 3;
            case RoomType.GrandPremier: return 2;
        }
        return 1;
    }

    string[] GetAmenitiesList()
    {
        return new string[] {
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
            "42 inch Plasma TV only",
            "Complimentary Newspaper",
            "Complimentary WiFi Service",
            "Mini Fridge",
            "Hair Dryer",
            "Complimentary Toiletries"
        };
    }

    string GetRandomEmail()
    {
        string[] domains = { "gmail.com", "hotmail.com", "yahoo.com" };
        string name = "guest" + UnityEngine.Random.Range(1000, 9999);
        return $"{name}@{domains[UnityEngine.Random.Range(0, domains.Length)]}";
    }

    string FormatRoomType(RoomType t)
    {
        switch (t)
        {
            case RoomType.ExecutiveSuite: return "Executive Suite";
            case RoomType.PremierSuite: return "Premier Suite";
            case RoomType.ClubSuite: return "Club Suite";
            case RoomType.GrandPremier: return "Grand Premier";
        }
        return t.ToString();
    }

    public RoomPanel FindRoomPanelByNumber(string number)
{
    foreach (var floor in floors)
    {
        foreach (var room in floor.roomPanels)
        {
            if (room.roomData != null && room.roomData.roomNumber == number)
                return room;
        }
    }
    return null;
}

public RoomHistoryManager historyManager;


}


