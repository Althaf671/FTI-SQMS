using FTI.SQMS.Web.SharedKernel.Enums;

namespace FTI.SQMS.Web.SharedKernel.Errors;

internal static class MachineLearningErrors
{
    private const string Domain = "MachineLearning";

    public static readonly Error ModelNotTrained =
        Error.Create(
            ErrorType.Conflict,
            $"{Domain}.ModelNotTrained",
            "Model prediksi belum terlatih (mode cold-start).",
            Domain);

    public static readonly Error InvalidPrediction =
        Error.Create(
            ErrorType.Conflict,
            $"{Domain}.InvalidPrediction",
            "Hasil prediksi waktu tunggu tidak valid.",
            Domain);

    public static Error DoesNotMeetMinimumSamples(int currentCount, int minimumSamples) =>
        Error.Create(
            ErrorType.Conflict,
            $"{Domain}.DoesNotMeetMinimumSamples",
            $"Jumlah sampel historis ({currentCount}) belum mencukupi batas minimum ({minimumSamples}) untuk melatih model.",
            Domain);

    public static readonly Error TrainingFailed =
        Error.Create(
            ErrorType.Conflict,
            $"{Domain}.TrainingFailed",
            "Terjadi kesalahan saat melatih ulang model prediksi.",
            Domain);
}
