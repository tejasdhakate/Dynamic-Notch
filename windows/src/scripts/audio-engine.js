/* ===================================================================
   AUDIO ENGINE & SYNCHRONIZED LYRICS PARSER
   =================================================================== */

import { soundFX } from './sound-effects.js';

export class AudioEngine {
  constructor() {
    this.audioCtx = null;
    this.analyser = null;
    this.isPlaying = false;
    this.currentTime = 45; // Simulated seconds
    this.duration = 200; // 3:20
    this.volume = 0.75;
    this.timerInterval = null;

    // Track Playlist Data
    this.playlist = [
      {
        title: 'Blinding Lights',
        artist: 'The Weeknd — After Hours',
        cover: 'https://images.unsplash.com/photo-1614613535308-eb5fbd3d2c17?w=300&auto=format&fit=crop&q=80',
        duration: 200,
        glowColor: 'rgba(255, 69, 58, 0.45)',
        lyrics: [
          { time: 0, text: "♪ [Synthwave Intro Beats] ♪" },
          { time: 14, text: "Yeah, yeah" },
          { time: 26, text: "I've been tryna call" },
          { time: 30, text: "I've been on my own for long enough" },
          { time: 38, text: "Maybe you can show me how to love, maybe" },
          { time: 46, text: "I'm going through withdrawals" },
          { time: 51, text: "You don't even have to do too much" },
          { time: 55, text: "You can turn me on with just a touch, baby" },
          { time: 65, text: "I look around and Sin City's cold and empty" },
          { time: 74, text: "No one's around to judge me" },
          { time: 82, text: "I can't see clearly when you're gone" },
          { time: 92, text: "I said, ooh, I'm blinded by the lights" },
          { time: 104, text: "No, I can't sleep until I feel your touch" },
          { time: 116, text: "I said, ooh, I'm drowning in the night" },
          { time: 128, text: "Oh, when I'm like this, you're the one I trust" }
        ]
      },
      {
        title: 'Starboy',
        artist: 'The Weeknd ft. Daft Punk',
        cover: 'https://images.unsplash.com/photo-1511671782779-c97d3d27a1d4?w=300&auto=format&fit=crop&q=80',
        duration: 230,
        glowColor: 'rgba(10, 132, 255, 0.45)',
        lyrics: [
          { time: 0, text: "♪ [Electro-Funk Intro] ♪" },
          { time: 12, text: "I'm tryna put you in the worst mood, ah" },
          { time: 18, text: "P1 cleaner than your church shoes, ah" },
          { time: 24, text: "Milli point two just to hurt you, ah" },
          { time: 30, text: "Look what you've done" },
          { time: 36, text: "I'm a motherfuckin' starboy" }
        ]
      },
      {
        title: 'Midnight City',
        artist: 'M83 — Hurry Up, We\'re Dreaming',
        cover: 'https://images.unsplash.com/photo-1518709268805-4e9042af9f23?w=300&auto=format&fit=crop&q=80',
        duration: 244,
        glowColor: 'rgba(191, 90, 242, 0.45)',
        lyrics: [
          { time: 0, text: "♪ [Iconic Synth Vocals] ♪" },
          { time: 20, text: "Waiting in a car" },
          { time: 24, text: "Waiting for a ride in the dark" },
          { time: 32, text: "The night city grows" },
          { time: 40, text: "Look and see her eyes, they keep the shine" }
        ]
      }
    ];

    this.currentTrackIndex = 0;
  }

  initContext() {
    if (!this.audioCtx) {
      const AudioContext = window.AudioContext || window.webkitAudioContext;
      this.audioCtx = new AudioContext();
      this.analyser = this.audioCtx.createAnalyser();
      this.analyser.fftSize = 64;
    }
    if (this.audioCtx.state === 'suspended') {
      this.audioCtx.resume();
    }
  }

  getCurrentTrack() {
    return this.playlist[this.currentTrackIndex];
  }

  play() {
    this.initContext();
    this.isPlaying = true;
    soundFX.playPop();

    if (this.timerInterval) clearInterval(this.timerInterval);
    this.timerInterval = setInterval(() => {
      if (this.currentTime < this.duration) {
        this.currentTime += 1;
        this.onTick();
      } else {
        this.next();
      }
    }, 1000);
  }

  pause() {
    this.isPlaying = false;
    if (this.timerInterval) clearInterval(this.timerInterval);
  }

  togglePlay() {
    if (this.isPlaying) {
      this.pause();
    } else {
      this.play();
    }
    return this.isPlaying;
  }

  next() {
    this.currentTrackIndex = (this.currentTrackIndex + 1) % this.playlist.length;
    this.currentTime = 0;
    this.duration = this.playlist[this.currentTrackIndex].duration;
    this.onTrackChange();
  }

  prev() {
    this.currentTrackIndex = (this.currentTrackIndex - 1 + this.playlist.length) % this.playlist.length;
    this.currentTime = 0;
    this.duration = this.playlist[this.currentTrackIndex].duration;
    this.onTrackChange();
  }

  seek(fraction) {
    this.currentTime = Math.floor(fraction * this.duration);
    this.onTick();
  }

  formatTime(secs) {
    const m = Math.floor(secs / 60);
    const s = Math.floor(secs % 60);
    return `${m}:${s < 10 ? '0' : ''}${s}`;
  }

  onTick() {
    // Hook called when playback progress advances
    if (this.onProgressUpdate) {
      this.onProgressUpdate(this.currentTime, this.duration);
    }
    if (this.onLyricsUpdate) {
      this.onLyricsUpdate(this.currentTime);
    }
  }

  onTrackChange() {
    if (this.onTrackChanged) {
      this.onTrackChanged(this.getCurrentTrack());
    }
    this.onTick();
  }
}

export const audioEngine = new AudioEngine();
