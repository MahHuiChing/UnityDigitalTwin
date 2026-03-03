using UnityEngine;
using System.Text;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Client.Options;
using System;
using System.Threading.Tasks;

public class MQTTManager : MonoBehaviour
{
    public static MQTTManager Instance;

    private IMqttClient client;

    public string brokerAddress = "localhost";
    public int brokerPort = 1883;

    public event Action<string, string> OnMessageReceived; // topic, payload

    async void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        DontDestroyOnLoad(gameObject);

        client = new MqttFactory().CreateMqttClient();

        var options = new MqttClientOptionsBuilder()
            .WithClientId("UnityHotelSystem")
            .WithTcpServer(brokerAddress, brokerPort)
            .Build();

        client.UseConnectedHandler(async e =>
        {
            Debug.Log("MQTT Connected!");

            // Subscribe to all hotel topics
            await client.SubscribeAsync("hotel/rooms/#");

            Debug.Log("Subscribed to hotel/rooms/#");
        });

        client.UseApplicationMessageReceivedHandler(e =>
        {
            string topic = e.ApplicationMessage.Topic;
            string payload = Encoding.UTF8.GetString(e.ApplicationMessage.Payload);

            OnMessageReceived?.Invoke(topic, payload);
        });

        try
        {
            await client.ConnectAsync(options);
        }
        catch (Exception ex)
        {
            Debug.LogError("MQTT connection failed: " + ex.Message);
        }
    }

    public async Task Publish(string topic, string message)
    {
        if (client == null || !client.IsConnected) return;

        var msg = new MqttApplicationMessageBuilder()
            .WithTopic(topic)
            .WithPayload(message)
            .Build();

        await client.PublishAsync(msg);
    }
}
