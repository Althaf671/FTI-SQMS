using System.ComponentModel.DataAnnotations;

namespace FTI.SQMS.Web.Infrastructures.Mqtt;

internal sealed class MqttOptions
{
    public const string SectionName = "Mqtt";

    public bool Enabled { get; set; }

    [Required(ErrorMessage = "Mqtt:Host tidak boleh kosong.")]
    public string Host { get; set; } = "localhost";

    [Range(1, 65535, ErrorMessage = "Mqtt:Port tidak valid.")]
    public int Port { get; set; } = 1883;

    public bool UseTls { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }

    [Required(ErrorMessage = "Mqtt:TopicPrefix tidak boleh kosong.")]
    public string TopicPrefix { get; set; } = "fti-sqms/kiosk";
}