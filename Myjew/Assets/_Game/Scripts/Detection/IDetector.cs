using LightEscape.Player;

namespace LightEscape.Detection
{
    public interface IDetector
    {
        float GetExposure(PlayerSamplePoints points);
    }
}
