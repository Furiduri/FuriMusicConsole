using System;

namespace FuriMusicConsole.Core.DSP;

public class SamplePlayer : IActivePlayer
{
    private float[]? _wavBuffer;
    private double _position;
    private float _speed = 1.0f;
    private bool _reverse;
    private bool _highPass;
    private bool _isActive;

    private float _lastLeftInput;
    private float _lastLeftOutput;
    private float _lastRightInput;
    private float _lastRightOutput;

    private const float HpfCoeff = 0.85f;

    public bool IsActive => _isActive;

    public void Trigger(float[] wavBuffer, float speed, bool reverse, bool highPass)
    {
        _wavBuffer = wavBuffer;
        _speed = speed > 0.0f ? speed : 1.0f;
        _reverse = reverse;
        _highPass = highPass;
        _isActive = true;

        _lastLeftInput = 0f;
        _lastLeftOutput = 0f;
        _lastRightInput = 0f;
        _lastRightOutput = 0f;

        if (_reverse)
        {
            _position = (wavBuffer.Length / 2) - 1;
        }
        else
        {
            _position = 0;
        }
    }

    public void Read(float[] buffer, int offset, int count)
    {
        if (!_isActive || _wavBuffer == null)
        {
            return;
        }

        int frames = count / 2;
        int wavFrames = _wavBuffer.Length / 2;

        for (int i = 0; i < frames; i++)
        {
            if (!_isActive) break;

            int idx1 = (int)Math.Floor(_position);
            int idx2 = _reverse ? idx1 - 1 : idx1 + 1;
            float t = (float)(_position - idx1);

            if (idx1 < 0 || idx1 >= wavFrames)
            {
                _isActive = false;
                break;
            }

            if (idx2 < 0 || idx2 >= wavFrames)
            {
                idx2 = idx1;
            }

            float left1 = _wavBuffer[idx1 * 2];
            float left2 = _wavBuffer[idx2 * 2];
            float left = left1 + (left2 - left1) * t;

            float right1 = _wavBuffer[idx1 * 2 + 1];
            float right2 = _wavBuffer[idx2 * 2 + 1];
            float right = right1 + (right2 - right1) * t;

            if (_highPass)
            {
                ApplyHpf(ref left, ref right);
            }

            // Mix into output buffer
            int leftIdx = offset + i * 2;
            int rightIdx = offset + i * 2 + 1;
            if (leftIdx < buffer.Length) buffer[leftIdx] += left;
            if (rightIdx < buffer.Length) buffer[rightIdx] += right;

            if (_reverse)
            {
                _position -= _speed;
                if (_position < 0)
                {
                    _isActive = false;
                }
            }
            else
            {
                _position += _speed;
                if (_position >= wavFrames)
                {
                    _isActive = false;
                }
            }
        }
    }

    private void ApplyHpf(ref float left, ref float right)
    {
        float newLeft = left - _lastLeftInput + HpfCoeff * _lastLeftOutput;
        _lastLeftInput = left;
        _lastLeftOutput = newLeft;
        left = newLeft;

        float newRight = right - _lastRightInput + HpfCoeff * _lastRightOutput;
        _lastRightInput = right;
        _lastRightOutput = newRight;
        right = newRight;
    }

    public void Reset()
    {
        _isActive = false;
        _wavBuffer = null;
        _position = 0;
        _lastLeftInput = 0f;
        _lastLeftOutput = 0f;
        _lastRightInput = 0f;
        _lastRightOutput = 0f;
    }
}
