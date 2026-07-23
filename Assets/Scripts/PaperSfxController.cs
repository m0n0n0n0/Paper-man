using UnityEngine;

public class PaperSfxController : MonoBehaviour
{
    [SerializeField] private PaperPlaneMover paperMover;
    [SerializeField] private AudioClip walkClip;
    [SerializeField] private AudioClip jumpClip;
    [SerializeField, Min(0.05f)] private float footstepInterval = 0.3f;
    [SerializeField, Range(0f, 1f)] private float walkVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float jumpVolume = 1f;

    private AudioSource walkAudioSource;
    private AudioSource jumpAudioSource;
    private float footstepTimer;

    private void Awake()
    {
        if (paperMover == null)
        {
            paperMover = GetComponent<PaperPlaneMover>();
        }

        walkAudioSource = CreateAudioSource();
        jumpAudioSource = CreateAudioSource();
    }

    private void OnEnable()
    {
        if (paperMover == null)
        {
            paperMover = GetComponent<PaperPlaneMover>();
        }

        if (paperMover != null)
        {
            paperMover.Jumped += PlayJump;
        }
    }

    private void OnDisable()
    {
        if (paperMover != null)
        {
            paperMover.Jumped -= PlayJump;
        }

        footstepTimer = 0f;
        if (walkAudioSource != null)
        {
            walkAudioSource.Stop();
        }
        if (jumpAudioSource != null)
        {
            jumpAudioSource.Stop();
        }
    }

    private void Update()
    {
        if (paperMover == null || Time.timeScale <= 0f ||
            !paperMover.IsMoving || !paperMover.IsGrounded)
        {
            footstepTimer = 0f;
            if (walkAudioSource != null && walkAudioSource.isPlaying)
            {
                walkAudioSource.Stop();
            }
            return;
        }

        footstepTimer -= Time.deltaTime;
        if (footstepTimer > 0f)
        {
            return;
        }

        if (walkClip != null && !walkAudioSource.isPlaying)
        {
            walkAudioSource.PlayOneShot(walkClip, walkVolume);
        }

        footstepTimer = footstepInterval;
    }

    private void PlayJump()
    {
        walkAudioSource?.Stop();
        footstepTimer = 0f;

        if (jumpClip != null)
        {
            jumpAudioSource.PlayOneShot(jumpClip, jumpVolume);
        }
    }

    private AudioSource CreateAudioSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        return source;
    }
}
