using System;

namespace FuriMusicConsole.Core.DSP;

public class AdsrEnvelope
{
    public float AttackTime { get; set; }
    public float DecayTime { get; set; }
    public float SustainLevel { get; set; }
    public float ReleaseTime { get; set; }

    public float GetEnvelopeLevel(double timeSinceTrigger, double timeSinceRelease, bool isTriggered)
    {
        if (isTriggered)
        {
            if (timeSinceTrigger < AttackTime)
            {
                if (AttackTime <= 0f) return 1.0f;
                return (float)(timeSinceTrigger / AttackTime);
            }
            else if (timeSinceTrigger < AttackTime + DecayTime)
            {
                if (DecayTime <= 0f) return SustainLevel;
                double decayProgress = (timeSinceTrigger - AttackTime) / DecayTime;
                return (float)(1.0 - (1.0 - SustainLevel) * decayProgress);
            }
            else
            {
                return SustainLevel;
            }
        }
        else
        {
            double timeAtRelease = timeSinceTrigger - timeSinceRelease;
            if (timeAtRelease < 0) timeAtRelease = 0;
            float releaseStartLevel = GetEnvelopeLevel(timeAtRelease, 0, true);

            if (timeSinceRelease >= ReleaseTime || ReleaseTime <= 0f)
            {
                return 0.0f;
            }
            double releaseProgress = timeSinceRelease / ReleaseTime;
            return (float)(releaseStartLevel * (1.0 - releaseProgress));
        }
    }
}
