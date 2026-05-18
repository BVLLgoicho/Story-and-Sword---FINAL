using UnityEngine;

public class MusicZoneTrigger : MonoBehaviour
{
    public AudioClip music;
    public AudioClip fallbackMusic;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        AudioManager.Instance?.PlayMusic(music);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (fallbackMusic != null)
            AudioManager.Instance?.PlayMusic(fallbackMusic);
    }
}
