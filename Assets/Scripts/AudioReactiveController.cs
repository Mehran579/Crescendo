using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class AudioReactiveController : MonoBehaviour
{
    public AudioSource audioSource;
    public Renderer targetRenderer;

    [Header("Audio Analysis")]
    public FFTWindow fftWindow = FFTWindow.BlackmanHarris;
    public int sampleSize = 1024;

    [Header("Sensitivity")]
    public float bassSensitivity = 35f;
    public float midsSensitivity = 50f;
    public float trebleSensitivity = 70f;

    [Header("Smoothing")]
    public float smoothSpeed = 8f;

    private float[] samples;
    private float bass;
    private float mids;
    private float treble;
    private float audioLevel;

    private MaterialPropertyBlock propertyBlock;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        samples = new float[sampleSize];
        propertyBlock = new MaterialPropertyBlock();
    }

    private void Update()
    {
        if (audioSource == null || targetRenderer == null)
            return;

        audioSource.GetSpectrumData(samples, 0, fftWindow);

        float targetBass = GetFrequencyBand(0, 10) * bassSensitivity;
        float targetMids = GetFrequencyBand(10, 80) * midsSensitivity;
        float targetTreble = GetFrequencyBand(80, 400) * trebleSensitivity;

        float targetLevel = (targetBass + targetMids + targetTreble) / 3f;

        float blend = Time.deltaTime * smoothSpeed;

        bass = Mathf.Lerp(bass, Mathf.Clamp01(targetBass), blend);
        mids = Mathf.Lerp(mids, Mathf.Clamp01(targetMids), blend);
        treble = Mathf.Lerp(treble, Mathf.Clamp01(targetTreble), blend);
        audioLevel = Mathf.Lerp(audioLevel, Mathf.Clamp01(targetLevel), blend);

        targetRenderer.GetPropertyBlock(propertyBlock);

        propertyBlock.SetFloat("_Bass", bass);
        propertyBlock.SetFloat("_Mids", mids);
        propertyBlock.SetFloat("_Treble", treble);
        propertyBlock.SetFloat("_AudioLevel", audioLevel);

        targetRenderer.SetPropertyBlock(propertyBlock);
    }

    private float GetFrequencyBand(int startIndex, int endIndex)
    {
        float sum = 0f;
        int count = 0;

        for (int i = startIndex; i < endIndex && i < samples.Length; i++)
        {
            sum += samples[i];
            count++;
        }

        return count > 0 ? sum / count : 0f;
    }
}
