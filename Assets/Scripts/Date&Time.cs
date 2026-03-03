using UnityEngine;
using TMPro;
using System;

public class DateTimeTMP : MonoBehaviour
{
    public TMP_Text dateTimeText;

    void Update()
    {
        DateTime now = DateTime.Now;

        // One line: yyyy-MM-dd | HH:mm:ss | Monday
        string output = $"{now:yyyy-MM-dd} | {now:HH:mm:ss} | {now:dddd}";

        dateTimeText.text = output;
    }
}
