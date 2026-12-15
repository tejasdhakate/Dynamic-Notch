/* ===================================================================
   MAIN APPLICATION COORDINATOR — DYNAMIC NOTCH & ISLAND ENGINE
   =================================================================== */

import { soundFX } from './sound-effects.js';
import { audioEngine } from './audio-engine.js';
import { AudioVisualizer } from './visualizer.js';
import { PhysicsEngine } from './physics.js';
import { HudAlertManager } from './hud-alerts.js';
import { SystemTelemetry } from './system-telemetry.js';
import { AmbientZenEngine } from './ambient-zen.js';
import { CustomizerStudio } from './customizer.js';

class DynamicNotchApp {
  constructor() {
    this.island = document.getElementById('dynamic-island');
    this.glow = document.getElementById('dynamic-ambient-glow');
    this.currentActivity = 'idle'; // 'idle', 'media', 'timer', 'telemetry', 'files', 'zen'
    this.activitiesList = ['idle', 'media', 'timer', 'telemetry', 'files', 'zen'];
    
    this.timerSeconds = 300; // 5 mins
    this.timerRunning = false;
    this.timerInterval = null;

    this.initModules();
    this.bindDOM();
    this.startClock();
  }

  initModules() {
    // 1. Audio Visualizer
    this.visualizer = new AudioVisualizer('compact-audio-canvas', 'media-visualizer-canvas', audioEngine);
    this.visualizer.start();

    // 2. Physics & Gestures
    this.physics = new PhysicsEngine(
      this.island,
      (action) => {
        if (action === 'expand') {
          if (this.currentActivity === 'idle') this.setActivity('media');
        } else if (action === 'collapse') {
          this.setActivity('idle');
        }
      },
      (direction) => {
        const idx = this.activitiesList.indexOf(this.currentActivity);
        const nextIdx = direction === 'next' 
          ? (idx + 1) % this.activitiesList.length 
          : (idx - 1 + this.activitiesList.length) % this.activitiesList.length;
        this.setActivity(this.activitiesList[nextIdx]);
      }
    );

    // 3. HUD Alerts Manager
    this.hud = new HudAlertManager(this.island, (isAlertActive) => {
      if (!isAlertActive) {
        this.restoreCurrentActivity();
      }
    });

    // 4. System Telemetry
    this.telemetry = new SystemTelemetry();
    this.telemetry.start();

    // 5. Ambient Zen Engine
    this.zen = new AmbientZenEngine();

    // 6. Customization Studio
    this.studio = new CustomizerStudio(this.island, this.physics);
  }

  bindDOM() {
    // Click Island to Expand / Collapse
    this.island.addEventListener('click', (e) => {
      // Ignore inner control clicks
      if (e.target.closest('button, input, .timeline-bar-wrapper, .zen-sound-card, .lyrics-line')) {
        return;
      }
      if (this.currentActivity === 'idle') {
        this.setActivity('media');
      } else {
        this.setActivity('idle');
      }
    });

    // Activity Quick Buttons
    document.querySelectorAll('.activity-card-btn').forEach(btn => {
      btn.addEventListener('click', () => {
        soundFX.playClick();
        document.querySelectorAll('.activity-card-btn').forEach(b => b.classList.remove('active'));
        btn.classList.add('active');
        const act = btn.getAttribute('data-activity');
        this.setActivity(act);
      });
    });

    // HUD Triggers
    document.querySelectorAll('.btn-hud-trigger').forEach(btn => {
      btn.addEventListener('click', () => {
        const hudType = btn.getAttribute('data-hud');
        this.hud.trigger(hudType);
      });
    });

    // Media Controls
    const btnPlayPause = document.getElementById('btn-play-pause');
    const playIcon = document.getElementById('play-icon');
    const btnPrev = document.getElementById('btn-prev');
    const btnNext = document.getElementById('btn-next');
    const lyricsToggle = document.getElementById('lyrics-toggle-btn');
    const lyricsDrawer = document.getElementById('lyrics-drawer');
    const timelineWrapper = document.getElementById('timeline-bar-wrapper');
    const volumeSlider = document.getElementById('media-volume-slider');

    if (btnPlayPause) {
      btnPlayPause.addEventListener('click', () => {
        const isPlaying = audioEngine.togglePlay();
        if (playIcon) {
          playIcon.setAttribute('data-lucide', isPlaying ? 'pause' : 'play');
          if (window.lucide) window.lucide.createIcons();
        }
      });
    }

    if (btnNext) btnNext.addEventListener('click', () => { audioEngine.next(); soundFX.playClick(); });
    if (btnPrev) btnPrev.addEventListener('click', () => { audioEngine.prev(); soundFX.playClick(); });

    if (lyricsToggle && lyricsDrawer) {
      lyricsToggle.addEventListener('click', () => {
        soundFX.playClick();
        lyricsToggle.classList.toggle('active');
        lyricsDrawer.classList.toggle('hidden');
        this.island.classList.toggle('has-lyrics');
      });
    }

    if (timelineWrapper) {
      timelineWrapper.addEventListener('click', (e) => {
        const rect = timelineWrapper.getBoundingClientRect();
        const fraction = Math.max(0, Math.min(1, (e.clientX - rect.left) / rect.width));
        audioEngine.seek(fraction);
        soundFX.playClick();
      });
    }

    if (volumeSlider) {
      volumeSlider.addEventListener('input', (e) => {
        audioEngine.volume = parseFloat(e.target.value);
      });
    }

    // Audio Engine Hooks
    audioEngine.onProgressUpdate = (current, total) => {
      const timeCurrentEl = document.getElementById('time-current');
      const timeTotalEl = document.getElementById('time-total');
      const progressBar = document.getElementById('timeline-progress');

      if (timeCurrentEl) timeCurrentEl.innerText = audioEngine.formatTime(current);
      if (timeTotalEl) timeTotalEl.innerText = audioEngine.formatTime(total);
      if (progressBar) progressBar.style.width = `${(current / total) * 100}%`;
    };

    audioEngine.onTrackChanged = (track) => {
      const titleEl = document.getElementById('track-title');
      const artistEl = document.getElementById('track-artist');
      const coverEl = document.getElementById('media-album-art');

      if (titleEl) titleEl.innerText = track.title;
      if (artistEl) artistEl.innerText = track.artist;
      if (coverEl) coverEl.src = track.cover;

      if (this.glow && track.glowColor) {
        this.glow.style.background = `radial-gradient(circle, ${track.glowColor} 0%, transparent 75%)`;
      }

      this.renderLyrics(track.lyrics);
    };

    audioEngine.onLyricsUpdate = (currentSecs) => {
      const lines = document.querySelectorAll('.lyrics-line');
      const track = audioEngine.getCurrentTrack();
      if (!track || !track.lyrics) return;

      track.lyrics.forEach((item, idx) => {
        if (currentSecs >= item.time) {
          lines.forEach(l => l.classList.remove('active'));
          const currentLine = lines[idx];
          if (currentLine) {
            currentLine.classList.add('active');
            currentLine.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
          }
        }
      });
    };

    // Initial Lyrics Render
    this.renderLyrics(audioEngine.getCurrentTrack().lyrics);

    // Timer Controls
    this.bindTimerControls();

    // File Drag Drop Simulator
    this.bindFileDropzone();

    // Zen Audio Controls
    this.bindZenControls();

    // Global Keybindings
    this.bindKeybindings();
  }

  renderLyrics(lyrics) {
    const container = document.getElementById('lyrics-scroll-container');
    if (!container) return;
    container.innerHTML = '';

    lyrics.forEach(item => {
      const p = document.createElement('p');
      p.className = 'lyrics-line';
      p.innerText = item.text;
      p.addEventListener('click', () => {
        audioEngine.seek(item.time / audioEngine.duration);
        soundFX.playClick();
      });
      container.appendChild(p);
    });
  }

  setActivity(activity) {
    this.currentActivity = activity;
    soundFX.playPop();

    // Hide all expanded views and alert views
    document.querySelectorAll('.island-content').forEach(el => el.classList.add('hidden'));

    // Remove state classes
    this.island.className = 'dynamic-island';

    if (activity === 'idle') {
      this.island.classList.add('state-idle');
      const compactEl = document.getElementById('content-compact');
      if (compactEl) compactEl.classList.remove('hidden');
      document.body.classList.remove('state-expanded');
    } else {
      document.body.classList.add('state-expanded');
      this.island.classList.add(`state-expanded-${activity}`);
      const actEl = document.getElementById(`content-${activity}`);
      if (actEl) actEl.classList.remove('hidden');
    }

    // Sync activity cards
    document.querySelectorAll('.activity-card-btn').forEach(btn => {
      btn.classList.toggle('active', btn.getAttribute('data-activity') === activity);
    });

    if (window.lucide) window.lucide.createIcons();
  }

  restoreCurrentActivity() {
    this.setActivity(this.currentActivity);
  }

  bindTimerControls() {
    const btnStart = document.getElementById('btn-timer-start');
    const btnPause = document.getElementById('btn-timer-pause');
    const btnReset = document.getElementById('btn-timer-reset');
    const compactBadge = document.getElementById('compact-timer-badge');
    const compactText = document.getElementById('compact-timer-text');

    if (btnStart) {
      btnStart.addEventListener('click', () => {
        soundFX.playClick();
        if (!this.timerRunning) {
          this.timerRunning = true;
          if (compactBadge) compactBadge.classList.remove('hidden');
          this.timerInterval = setInterval(() => {
            if (this.timerSeconds > 0) {
              this.timerSeconds--;
              this.updateTimerDisplay();
            } else {
              clearInterval(this.timerInterval);
              this.timerRunning = false;
              soundFX.playTimerAlarm();
              this.hud.trigger('charging');
            }
          }, 1000);
        }
      });
    }

    if (btnPause) {
      btnPause.addEventListener('click', () => {
        soundFX.playClick();
        this.timerRunning = false;
        if (this.timerInterval) clearInterval(this.timerInterval);
      });
    }

    if (btnReset) {
      btnReset.addEventListener('click', () => {
        soundFX.playClick();
        this.timerRunning = false;
        if (this.timerInterval) clearInterval(this.timerInterval);
        this.timerSeconds = 300;
        this.updateTimerDisplay();
        if (compactBadge) compactBadge.classList.add('hidden');
      });
    }

    document.querySelectorAll('.chip-preset').forEach(chip => {
      chip.addEventListener('click', () => {
        soundFX.playClick();
        this.timerSeconds = parseInt(chip.getAttribute('data-seconds'));
        this.updateTimerDisplay();
      });
    });
  }

  updateTimerDisplay() {
    const m = Math.floor(this.timerSeconds / 60);
    const s = this.timerSeconds % 60;
    const str = `${m < 10 ? '0' : ''}${m}:${s < 10 ? '0' : ''}${s}`;

    const digitsEl = document.getElementById('timer-digits');
    const compactText = document.getElementById('compact-timer-text');
    const ringEl = document.getElementById('timer-ring-progress');

    if (digitsEl) digitsEl.innerText = str;
    if (compactText) compactText.innerText = str;

    if (ringEl) {
      const total = 300;
      const progress = (this.timerSeconds / total) * 326.7;
      ringEl.style.strokeDashoffset = (326.7 - progress).toString();
    }
  }

  bindFileDropzone() {
    const dropzone = document.getElementById('file-dropzone');
    const progressRow = document.getElementById('file-active-progress');
    const compactBadge = document.getElementById('compact-file-badge');

    if (dropzone) {
      dropzone.addEventListener('dragover', (e) => {
        e.preventDefault();
        dropzone.classList.add('drag-over');
      });

      dropzone.addEventListener('dragleave', () => {
        dropzone.classList.remove('drag-over');
      });

      dropzone.addEventListener('drop', (e) => {
        e.preventDefault();
        dropzone.classList.remove('drag-over');
        soundFX.playPop();
        if (progressRow) progressRow.classList.remove('hidden');
        if (compactBadge) compactBadge.classList.remove('hidden');
      });

      dropzone.addEventListener('click', () => {
        soundFX.playPop();
        if (progressRow) progressRow.classList.toggle('hidden');
        if (compactBadge) compactBadge.classList.toggle('hidden');
      });
    }
  }

  bindZenControls() {
    ['rain', 'pinknoise', 'vinyl', 'campfire'].forEach(snd => {
      const btn = document.getElementById(`toggle-sound-${snd}`);
      const vol = document.getElementById(`vol-sound-${snd}`);
      const card = btn ? btn.closest('.zen-sound-card') : null;

      if (btn && card) {
        btn.addEventListener('click', () => {
          const isPlaying = this.zen.toggleSound(snd);
          card.classList.toggle('playing', isPlaying);
          soundFX.playClick();
        });
      }

      if (vol) {
        vol.addEventListener('input', (e) => {
          this.zen.setVolume(snd, e.target.value);
        });
      }
    });
  }

  bindKeybindings() {
    window.addEventListener('keydown', (e) => {
      if (e.target.tagName === 'INPUT') return;

      if (e.code === 'Space') {
        e.preventDefault();
        audioEngine.togglePlay();
      } else if (e.key === 'Escape') {
        this.setActivity('idle');
      } else if (e.key === '1') {
        this.setActivity('idle');
      } else if (e.key === '2') {
        this.setActivity('media');
      } else if (e.key === '3') {
        this.setActivity('timer');
      } else if (e.key === '4') {
        this.setActivity('telemetry');
      } else if (e.key === '5') {
        this.setActivity('files');
      } else if (e.key === '6') {
        this.setActivity('zen');
      } else if (e.key.toLowerCase() === 'h') {
        this.hud.trigger('charging');
      }
    });
  }

  startClock() {
    const clockEl = document.getElementById('compact-clock');
    const update = () => {
      const now = new Date();
      let hours = now.getHours();
      let mins = now.getMinutes();
      if (clockEl) {
        clockEl.innerText = `${hours < 10 ? '0' : ''}${hours}:${mins < 10 ? '0' : ''}${mins}`;
      }
    };
    setInterval(update, 1000);
    update();
  }
}

// Start app on DOM ready
document.addEventListener('DOMContentLoaded', () => {
  window.dynamicNotch = new DynamicNotchApp();
});
