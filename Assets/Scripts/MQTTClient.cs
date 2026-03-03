using System.Text;
using UnityEngine;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Client.Options;

public class MQTTClient : MonoBehaviour
{
    private IMqttClient mqttClient;

    async void Start()
    {
        // Create MQTT client
        mqttClient = new MqttFactory().CreateMqttClient();

        // Setup client options
        var options = new MqttClientOptionsBuilder()
            .WithClientId("UnityClient")
            .WithTcpServer("localhost", 1883) // your Mosquitto broker
            .Build();

        // When connected
        mqttClient.UseConnectedHandler(async e =>
        {
            Debug.Log("Connected to MQTT broker");
            await mqttClient.SubscribeAsync("unity/test");
            Debug.Log("Subscribed to topic: unity/test");
        });

        // When a message is received
        mqttClient.UseApplicationMessageReceivedHandler(e =>
        {
            string payload = Encoding.UTF8.GetString(e.ApplicationMessage.Payload);
            Debug.Log("Message received: " + payload);
        });

        // Connect to broker
        try
        {
            await mqttClient.ConnectAsync(options);
        }
        catch (System.Exception ex)
        {
            Debug.LogError("MQTT connection failed: " + ex.Message);
        }
    }

    public async void PublishMessage(string message)
    {
        if (mqttClient.IsConnected)
        {
            var mqttMessage = new MqttApplicationMessageBuilder()
                .WithTopic("unity/test")
                .WithPayload(message)
                .Build();

            await mqttClient.PublishAsync(mqttMessage);
            Debug.Log("Published: " + message);
        }
    }
}
