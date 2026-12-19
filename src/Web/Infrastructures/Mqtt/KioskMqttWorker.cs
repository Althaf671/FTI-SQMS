using System.Text;
using System.Text.Json;
using FTI.SQMS.Web.Modules.Devices.Interfaces;
using Microsoft.Extensions.Options;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Protocol;

namespace FTI.SQMS.Web.Infrastructures.Mqtt;

internal sealed class KioskMqttWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly MqttOptions _options;
    private readonly ILogger<KioskMqttWorker> _logger;

    public KioskMqttWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<MqttOptions> options,
        ILogger<KioskMqttWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("MQTT worker dinonaktifkan (Mqtt:Enabled = false).");
            return;
        }

        var factory = new MqttFactory();
        using var client = factory.CreateMqttClient();

        client.ApplicationMessageReceivedAsync += e => HandleMessageAsync(e, stoppingToken);

        var topicFilter = $"{_options.TopicPrefix.TrimEnd('/')}/+/status";

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!client.IsConnected)
                {
                    var builder = new MqttClientOptionsBuilder()
                        .WithTcpServer(_options.Host, _options.Port)
                        .WithClientId($"fti-sqms-web-{Environment.MachineName}")
                        .WithCleanSession();

                    if (!string.IsNullOrWhiteSpace(_options.Username))
                        builder.WithCredentials(_options.Username, _options.Password);

                    if (_options.UseTls)
                        builder.WithTlsOptions(o => o.UseTls());

                    await client.ConnectAsync(builder.Build(), stoppingToken);
                    await client.SubscribeAsync(
                        new MqttTopicFilterBuilder()
                            .WithTopic(topicFilter)
                            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                            .Build(),
                        stoppingToken);

                    _logger.LogInformation("MQTT terhubung ke {Host}:{Port}, subscribe {Topic}",
                        _options.Host, _options.Port, topicFilter);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gagal terhubung ke broker MQTT {Host}:{Port}. Coba lagi dalam 5 detik...",
                    _options.Host, _options.Port);
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        if (client.IsConnected)
            await client.DisconnectAsync();
    }

    private async Task HandleMessageAsync(
        MqttApplicationMessageReceivedEventArgs args,
        CancellationToken cancellationToken)
    {
        try
        {
            var payload = Encoding.UTF8.GetString(args.ApplicationMessage.PayloadSegment);
            var message = JsonSerializer.Deserialize<KioskStatusPayload>(
                payload,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            var deviceCode = message?.DeviceCode;
            if (string.IsNullOrWhiteSpace(deviceCode))
            {
                var segments = args.ApplicationMessage.Topic.Split('/');
                if (segments.Length >= 2)
                    deviceCode = segments[^2];
            }

            if (string.IsNullOrWhiteSpace(deviceCode))
                return;

            using var scope = _scopeFactory.CreateScope();
            var devicesCommand = scope.ServiceProvider.GetRequiredService<IDevicesCommandService>();

            if (string.Equals(message?.Status, "offline", StringComparison.OrdinalIgnoreCase))
            {
                await devicesCommand.MarkOfflineAsync(deviceCode, cancellationToken);
                _logger.LogInformation("Perangkat Kiosk {DeviceCode} berstatus Offline.", deviceCode);
            }
            else
            {
                await devicesCommand.RecordHeartbeatAsync(deviceCode, payload, cancellationToken);
                _logger.LogDebug("Heartbeat diterima dari {DeviceCode}.", deviceCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Gagal memproses pesan MQTT pada topik {Topic}.", args.ApplicationMessage.Topic);
        }
    }

    private sealed class KioskStatusPayload
    {
        public string? DeviceCode { get; set; }
        public string? Status { get; set; }
        public string? Firmware { get; set; }
    }
}