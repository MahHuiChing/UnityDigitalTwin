using UnityEngine;
using XCharts.Runtime;
using System.Collections.Generic;

public class HotelEnergyWaterRealtimeChart : MonoBehaviour
{
    [Header("XCharts LineChart")]
    public LineChart lineChart;

    [Header("Floor Room Manager")]
    public FloorRoomManager floorRoomManager;

    private Serie energySerie;
    private Serie waterSerie;

    [Header("Realtime Settings")]
    public float updateInterval = 1f; // seconds
    public int maxPoints = 20; // max points displayed in graph

    private float timer = 0f;


    void Start()
    {
        if (lineChart == null || floorRoomManager == null)
        {
            Debug.LogError("Assign LineChart and FloorRoomManager in the inspector.");
            return;
        }

        // Remove old series
        lineChart.RemoveAllSerie();

        // Add Energy series
        energySerie = lineChart.AddSerie<Line>("Energy");
        energySerie.lineType = LineType.Smooth;
        energySerie.lineStyle.color = Color.yellow;

        // Add Water series
        waterSerie = lineChart.AddSerie<Line>("Water");
        waterSerie.lineType = LineType.Smooth;
        waterSerie.lineStyle.color = Color.cyan;

        // Set X-axis to category
        var xAxis = lineChart.GetChartComponent<XAxis>();
        if (xAxis != null)
        {
            xAxis.type = Axis.AxisType.Category;
            xAxis.data.Clear();
        }
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= updateInterval)
        {
            timer = 0f;
            AddRealtimeData();
        }
    }

    void AddRealtimeData()
    {
        float totalEnergy = 0f;
        float totalWater = 0f;

        foreach (var floor in floorRoomManager.floors)
        {
            foreach (var room in floor.roomPanels)
            {
                if (room.roomData != null)
                {
                    totalEnergy += room.roomData.energyConsumption;
                    totalWater += room.roomData.waterConsumption;
                }
            }
        }

        // Use timestamp as X-axis label
        string xLabel = System.DateTime.Now.ToString("HH:mm:ss"); // e.g., 14:32:10

        // Add X-axis label
        var xAxis = lineChart.GetChartComponent<XAxis>();
        if (xAxis != null)
            xAxis.AddData(xLabel);

        // Add data points
        energySerie.AddData(totalEnergy);
        waterSerie.AddData(totalWater);

        // Remove old points for scrolling
        if (energySerie.data.Count > maxPoints)
        {
            energySerie.data.RemoveAt(0);
            waterSerie.data.RemoveAt(0);
            if (xAxis != null && xAxis.data.Count > 0)
                xAxis.data.RemoveAt(0);
        }

        lineChart.RefreshChart();
    }

}
