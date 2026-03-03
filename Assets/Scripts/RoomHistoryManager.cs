using UnityEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

public class RoomHistoryManager : MonoBehaviour
{
    [Serializable]
    public class RoomHistoryEntry
    {
        public string roomNumber;
        public string status;
        public int totalGuests;
        public string checkIn;
        public string checkOut;
        public float roomPrice;
        public float energyConsumption;
        public float waterConsumption;
        public bool mainPower;
        public float temperature;
        public float humidity;
        public string[] amenities;
        public DateTime timestamp;
    }

    private List<RoomHistoryEntry> roomHistory = new List<RoomHistoryEntry>();

    // Add a new entry to the history
    public void LogRoom(FloorRoomManager.RoomPanel roomPanel)
    {
        if (roomPanel == null || roomPanel.roomData == null) return;

        RoomHistoryEntry entry = new RoomHistoryEntry
        {
            roomNumber = roomPanel.roomData.roomNumber,
            status = roomPanel.roomData.status,
            totalGuests = roomPanel.roomData.totalGuests,
            roomPrice = roomPanel.roomData.roomPrice,
            energyConsumption = roomPanel.roomData.energyConsumption,
            waterConsumption = roomPanel.roomData.waterConsumption,
            mainPower = roomPanel.roomData.mainPower,
            temperature = roomPanel.roomData.temperature,
            humidity = roomPanel.roomData.humidity,
            timestamp = DateTime.Now
        };

        roomHistory.Add(entry);
    }

    // Export all history to CSV
    public void ExportHistoryToCSV()
    {
        if (roomHistory.Count == 0)
        {
            Debug.Log("No history data to export.");
            return;
        }

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("Timestamp,RoomNumber,Status,TotalGuests,RoomPrice,EnergyConsumption,WaterConsumption,MainPower,Temperature,Humidity");

        foreach (var entry in roomHistory)
        {
            sb.AppendLine($"{entry.timestamp:yyyy-MM-dd HH:mm:ss},{entry.roomNumber},{entry.status},{entry.totalGuests},{entry.roomPrice},{entry.energyConsumption:F2},{entry.waterConsumption:F2},{entry.mainPower},{entry.temperature:F1},{entry.humidity:F1}");
        }

        string folder = Path.Combine(Application.persistentDataPath, "Exports");
        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, $"HotelHistory_{DateTime.Now:yyyyMMdd_HHmmss}.csv");

        File.WriteAllText(path, sb.ToString());
        Debug.Log("Exported full room history to: " + path);
    }
}
