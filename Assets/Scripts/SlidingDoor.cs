using UnityEngine;

public class SlidingDoor : MonoBehaviour
{
    [Header("Door Settings")]
    public Vector3 slideDirection = Vector3.left;
    public float slideDistance = 1.5f;
    public float speed = 2.0f;

    [Header("Room Info")]
    public string roomNumber;
    public FloorRoomManager floorRoomManager;

    private Vector3 closedPosition;
    private Vector3 openPosition;
    private bool isOpen = false;

    void Start()
    {
        closedPosition = transform.localPosition;
        openPosition = closedPosition + (slideDirection * slideDistance);

        SyncFromRoomData();
    }

    public void SetupDoor(string newRoomNumber)
    {
        roomNumber = newRoomNumber;

        var roomPanel = floorRoomManager.FindRoomPanelByNumber(roomNumber);

        if (roomPanel != null && roomPanel.roomData != null)
        {
            isOpen = roomPanel.roomData.doorOpen; // Sync state from data
        }
        else
        {
            Debug.LogWarning($"SlidingDoor: No roomData found for {roomNumber}");
        }
    }

    void Update()
    {
        Vector3 target = isOpen ? openPosition : closedPosition;
        transform.localPosition = Vector3.MoveTowards(
            transform.localPosition, 
            target, 
            speed * Time.deltaTime
        );
    }

    private void OnMouseDown()
    {
        ToggleDoor();
    }

    public void ToggleDoor()
    {
        isOpen = !isOpen;

        Debug.Log($"Door {(isOpen ? "OPENED" : "CLOSED")} for room {roomNumber}");

        UpdateDoorUI();
    }

    private void UpdateDoorUI()
    {
        if (floorRoomManager == null) return;

        var roomPanel = floorRoomManager.FindRoomPanelByNumber(roomNumber);
        if (roomPanel != null && roomPanel.roomData != null)
        {
            // Update room data
            roomPanel.roomData.doorOpen = isOpen;

            // Update dynamic UI status for the dashboard
            floorRoomManager.UpdateRoomDynamicData(roomPanel);

            // If room detail panel is open, refresh it
            if (floorRoomManager.currentRoomPanel == roomPanel &&
                floorRoomManager.roomDetailPanel != null &&
                floorRoomManager.roomDetailPanel.activeSelf)
            {
                floorRoomManager.RefreshRoomDetail(roomPanel);
            }

            // Update summary totals
            floorRoomManager.UpdateSummaryPanel();
        }
    }

    public void SyncFromRoomData()
    {
        if (floorRoomManager == null) return;

        var roomPanel = floorRoomManager.FindRoomPanelByNumber(roomNumber);
        if (roomPanel != null && roomPanel.roomData != null)
        {
            isOpen = roomPanel.roomData.doorOpen;
        }
    }
}
