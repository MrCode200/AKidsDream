using Godot;
using System.Collections.Generic;
using System.Threading.Tasks;
using AKidsDream.Utilities.Logging;

using Serilog;

[Tool]
[GlobalClass]
[Icon("res://Entities/Units/Components/AnimationComponent/animation.svg")]
public partial class AnimationComponent : Node
{
    [Export] public AnimatedSprite2D Animator;
    [Export] public StringName DefaultAnimation = "Idle";
    [Export] public string AnimationNamePrefix = "";

    private ILogger _log = GameLogger.For<AnimationComponent>();

    private readonly HashSet<int> _reachedFrames = [];
    private StringName _activeAnimation;
    private int _currentFrame = -1;
    private int _loopCount;
    
    [Signal]
    private delegate void RunWaitChecksEventHandler();

    public void Init(string animationNamePrefix, string gameLoggerNameTag, string gameLoggerIdTag)
    {
        AnimationNamePrefix = animationNamePrefix;

        _log = _log.ForContext("NameTag", gameLoggerNameTag)
            .ForContext("IdTag", gameLoggerIdTag);

        if (Animator == null) return;

        Animator.AnimationLooped += OnAnimationLooped;
        Animator.AnimationFinished += OnAnimationFinished;
        Animator.FrameChanged += OnFrameChanged;
        Animator.AnimationChanged += OnAnimationChanged;

        if (string.IsNullOrEmpty(DefaultAnimation))
            return;

        // Play Default Animation
        var defaultAnimationName = CreateAnimationString(DefaultAnimation);

        if (!Animator.SpriteFrames.HasAnimation(defaultAnimationName))
        {
            _log.Here().Warn("Default animation '{DefaultAnimation}' not found in sprite frames", defaultAnimationName);
            return;
        }

        PlayAnimation(DefaultAnimation);
    }

    private StringName CreateAnimationString(StringName animationName)
    {
        if (animationName.ToString().StartsWith(AnimationNamePrefix))
            return animationName;

        return $"{AnimationNamePrefix}{animationName}";
    }

    /// <summary>
    /// Plays the specified animation from <see cref="Animator"/>.
    /// </summary>
    /// <param name="animationName">The animation name. If the animation already contains the <see cref="AnimationNamePrefix"/>, this function call is redundend.
    /// try calling AnimatedSprite2D.Play(animationName) directly.</param>
    public void PlayAnimation(StringName animationName)
    {
        var animationString = CreateAnimationString(animationName);
        if (!Animator.SpriteFrames.HasAnimation(animationString))
        {
            _log.Here().Warn("Animation not found: '{AnimationString}'", animationString);
            return;
        }

        _log.Here().Debug("Playing animation '{AnimationString}'", animationString);
        Animator.Play(animationString);
    }

    public void StopAnimation(bool tryPlayDefault = true)
    {
        Animator.Stop();

        EmitSignal(SignalName.RunWaitChecks);
        ResetTracking();

        if (tryPlayDefault)
            TryPlayDefaultAnimation();
    }

// -- UTIL MEHTODS --

    public int GetCurrentFrame() => _currentFrame;

    public int GetLoopCount() => _loopCount;

    public StringName GetCurrentAnimation() => _activeAnimation;

    public bool HasReachedFrame(int frame) => _reachedFrames.Contains(frame);

    public int GetAnimationFrameCount()
    {
        if (Animator.SpriteFrames == null || _activeAnimation == null)
            return 0;
        return Animator.SpriteFrames.GetFrameCount(_activeAnimation);
    }

    public void ResetTracking()
    {
        _currentFrame = -1;
        _loopCount = 0;
        _reachedFrames.Clear();
        _activeAnimation = new StringName("");
    }

    private void TryPlayDefaultAnimation()
    {
        if (!string.IsNullOrEmpty(DefaultAnimation))
        {
            PlayAnimation(DefaultAnimation);
        }
    }

// -- WAIT METHODS --
    /// <summary>
    /// Waits until the animation reaches a specific frame.
    /// </summary>
    /// <param name="targetFrame">The frame number to wait for.</param>
    public async Task WaitForTargetFrame(int targetFrame)
    {
        var targetAnimation = _activeAnimation;
        while (Animator.IsPlaying() && targetAnimation == _activeAnimation && _currentFrame != targetFrame)
            await ToSignal(this, SignalName.RunWaitChecks);
    }

    public async Task WaitForTargetLoop(int targetLoop)
    {
        var targetAnimation = _activeAnimation;
        while (Animator.IsPlaying() && targetAnimation == _activeAnimation && _loopCount < targetLoop)            
            await ToSignal(this, SignalName.RunWaitChecks);
    }

    /// <summary>
    /// Waits until the animation has looped a specific number of times.
    /// </summary>
    /// <param name="loopCount">The target loop count to wait for.</param>
    public async Task WaitForLoopCount(int loopCount)
    {
        await WaitForFrames(loopCount * GetAnimationFrameCount());
    }

    /// <summary>
    /// Waits for a specific number of frames to pass from the current frame.
    /// </summary>
    /// <param name="frameCount">The number of frames to wait for.</param>
    public async Task WaitForFrames(int frameCount)
    {
        var currentFrame = (_currentFrame >= 0) ? _currentFrame : 0;
        var targetFrame = (currentFrame + frameCount) % GetAnimationFrameCount();
        var targetLoops = (currentFrame + frameCount) / GetAnimationFrameCount();

        var targetAnimation = _activeAnimation;
        while (
            Animator.IsPlaying()
            && targetAnimation == _activeAnimation
            && ( // While Loop count hasn't been reached, don't yet check for frames
                _loopCount < targetLoops ||
                _loopCount == targetLoops && _currentFrame < targetFrame
            )
        )
            await ToSignal(this, SignalName.RunWaitChecks);
    }

// -- ON SIGNALS --

    private void OnFrameChanged()
    {
        var frame = Animator.Frame;
        if (frame == _currentFrame)
            return;
        
        _currentFrame = frame;
        _reachedFrames.Add(_currentFrame);
        
        EmitSignal(SignalName.RunWaitChecks);
    }

    private void OnAnimationChanged()
    {
        ResetTracking();
        _activeAnimation = Animator.Animation;
        
        EmitSignal(SignalName.RunWaitChecks);
    }

    private void OnAnimationLooped()
    {
        _loopCount++;
        _reachedFrames.Clear();
        
        EmitSignal(SignalName.RunWaitChecks);
    }

    private void OnAnimationFinished()
    {
        _loopCount++;
        _log.Here().Debug("Animation finished. Loop count: {LoopCount}", _loopCount);

        EmitSignal(SignalName.RunWaitChecks);
        
        TryPlayDefaultAnimation();
    }
}