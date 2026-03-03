using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Linq;
using System.Globalization;

public class SmokeAlarmManager : MonoBehaviour
{
    // Singleton to access from anywhere
    public static SmokeAlarmManager Instance;

    // Settings
    public float tempThreshold = 50.0f;
    public AudioClip alarmClip;

    // References
    public AudioSource dashboardAudioSource;
    public TMP_Text alertListText;

    // Keep track of which rooms are burning
    private HashSet<string> burningRooms = new HashSet<string>();

    private void Awake()
    {
        Instance = this;
    }

    public bool CheckSmokeRisk(string roomID, float currentTemp)
    {
        if (currentTemp >= tempThreshold)
        {
            // If this is a NEW fire, add it to list and update UI
            if (!burningRooms.Contains(roomID))
            {
                burningRooms.Add(roomID);
                UpdateSystem();
            }
            return true;
        }
        else
        {
            // REMOVE from fire list
            if (burningRooms.Contains(roomID))
            {
                burningRooms.Remove(roomID);
                UpdateSystem();
            }
            return false;
        }
    }

    void UpdateSystem()
    {
        if (alertListText != null)
        {
            if (burningRooms.Count == 0) alertListText.text = ""; // Clear text if safe
            else
            {
                // Join the list into a string: "1-01\n1-05\n1-06"
                alertListText.text = "ALARM DETECTED:\n" + string.Join("\n", burningRooms);
            }
        }
        if (burningRooms.Count > 0)
        {
            if (!dashboardAudioSource.isPlaying)
            {
                dashboardAudioSource.clip = alarmClip;
                dashboardAudioSource.loop = true;
                dashboardAudioSource.Play();
            }
        }
        else
        {
            dashboardAudioSource.Stop();
        }
    }
}
