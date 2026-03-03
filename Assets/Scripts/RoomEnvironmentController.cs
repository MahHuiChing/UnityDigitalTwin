using UnityEngine;

public class RoomEnvironmentController : MonoBehaviour
{
    public FloorRoomManager.RoomPanel assignedRoom;

    public void SetTemperature(float temp)
    {
        assignedRoom.roomData.temperature = temp;
    }

    public void SetHumidity(float hum)
    {
        assignedRoom.roomData.humidity = hum;
    }

    public void SetPower(bool on)
    {
        assignedRoom.roomData.mainPower = on;
    }
}
