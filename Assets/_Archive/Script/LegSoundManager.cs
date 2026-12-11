using UnityEngine;

public class LegSoundManager : MonoBehaviour
{
    public AudioClip waveSound;
    public AudioClip grassSound;
    public AudioClip stoneSound;
    public AudioClip fishSound;

    private AudioSource audioSource;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        PlaySoundBasedOnTag(collision.gameObject.tag);
    }

    private void OnTriggerEnter(Collider other)
    {
        PlaySoundBasedOnTag(other.gameObject.tag);
    }

    void PlaySoundBasedOnTag(string tag)
    {
        if (!CompareTag("Leg"))
        {
            // 이 스크립트가 Leg 태그 붙은 오브젝트에 있어야 하기 때문에 Leg 아닌 경우 무시
            return;
        }

        switch (tag)
        {
            case "Wave":
                PlaySound(waveSound);
                break;
            case "Grass":
                PlaySound(grassSound);
                break;
            case "Stone":
                PlaySound(stoneSound);
                break;
            case "Fish":
                PlaySound(fishSound);
                break;
            default:
                break;
        }
    }

    void PlaySound(AudioClip clip)
    {
        if (clip == null) return;
        audioSource.clip = clip;
        audioSource.Play();
    }
}
