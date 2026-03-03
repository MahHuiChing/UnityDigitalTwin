using UnityEngine;

public class LightSwitch : MonoBehaviour
{
    [Header("Light Settings")]
    public Light ceilingLight;
    public AudioSource clickSound;

    [Header("Room Info")]
    public string roomNumber;
    public FloorRoomManager floorRoomManager;

    private bool isOn;

    void Start()
    {
        if (ceilingLight != null)
            isOn = ceilingLight.enabled;
        else
            Debug.LogError("No Light assigned to the LightSwitch script.");

        SyncFromRoomData(); // ensure synced with room data at start
    }

    public void SetupSwitch(string newRoomNumber)
    {
        roomNumber = newRoomNumber;

        // Find the data for this room
        var roomPanel = floorRoomManager.FindRoomPanelByNumber(roomNumber);

        if (roomPanel != null && roomPanel.roomData != null)
        {
            isOn = roomPanel.roomData.mainPower; // Get saved state
            if (ceilingLight != null)
                ceilingLight.enabled = isOn; // Update visual light
        }
        else
            Debug.LogWarning($"LightSwitch: Could not find data for room {roomNumber}");
    }

    private void OnMouseDown()
    {
        ToggleLight();
    }

    public void ToggleLight()
    {
        if (ceilingLight == null) return;

        isOn = !isOn;
        ceilingLight.enabled = isOn;

        if (clickSound != null)
            clickSound.Play();

        ToggleLightUI();

        Debug.Log($"Light switched {(isOn ? "ON" : "OFF")} for room {roomNumber}");
    }

    private void ToggleLightUI()
    {
        if (floorRoomManager == null) return;

        var roomPanel = floorRoomManager.FindRoomPanelByNumber(roomNumber);
        if (roomPanel != null && roomPanel.roomData != null)
        {
            roomPanel.roomData.mainPower = isOn;
            floorRoomManager.UpdateRoomDynamicData(roomPanel);

            if (floorRoomManager.currentRoomPanel == roomPanel &&
                floorRoomManager.roomDetailPanel != null &&
                floorRoomManager.roomDetailPanel.activeSelf)
            {
                floorRoomManager.RefreshRoomDetail(roomPanel);
            }

            floorRoomManager.UpdateSummaryPanel();
        }
    }

    public void SyncFromRoomData()
    {
        if (floorRoomManager == null) return;

        var roomPanel = floorRoomManager.FindRoomPanelByNumber(roomNumber);
        if (roomPanel != null && roomPanel.roomData != null)
        {
            isOn = roomPanel.roomData.mainPower;
            if (ceilingLight != null)
                ceilingLight.enabled = isOn;
        }
    }
}
