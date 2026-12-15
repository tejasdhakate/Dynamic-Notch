/* ===================================================================
   STUDIO CONTROLLER & CUSTOMIZATION SETTINGS
   =================================================================== */

import { soundFX } from './sound-effects.js';

export class CustomizerStudio {
  constructor(islandElement, physicsEngine) {
    this.island = islandElement;
    this.physics = physicsEngine;
    this.bindEvents();
  }

  bindEvents() {
    // 1. Studio Drawer Expand / Collapse Handle
    const drawer = document.getElementById('control-panel-drawer');
    const handleBtn = document.getElementById('drawer-handle-btn');

    if (handleBtn && drawer) {
      handleBtn.addEventListener('click', () => {
        soundFX.playClick();
        drawer.classList.toggle('collapsed');
      });
    }

    // 2. Tabs Navigation
    document.querySelectorAll('.tab-btn').forEach(btn => {
      btn.addEventListener('click', (e) => {
        soundFX.playClick();
        document.querySelectorAll('.tab-btn').forEach(b => b.classList.remove('active'));
        document.querySelectorAll('.studio-tab-content').forEach(c => c.classList.remove('active'));

        btn.classList.add('active');
        const tabId = btn.getAttribute('data-tab');
        const content = document.getElementById(tabId);
        if (content) content.classList.add('active');
      });
    });

    // 3. Surface Mode (Floating Dynamic Island vs Hardware Top Notch)
    const btnFloating = document.getElementById('btn-mode-floating');
    const btnNotch = document.getElementById('btn-mode-notch');

    if (btnFloating && btnNotch) {
      btnFloating.addEventListener('click', () => {
        soundFX.playClick();
        btnFloating.classList.add('active');
        btnNotch.classList.remove('active');
        document.body.classList.remove('mode-notch');
        document.body.classList.add('mode-floating');
      });

      btnNotch.addEventListener('click', () => {
        soundFX.playClick();
        btnNotch.classList.add('active');
        btnFloating.classList.remove('active');
        document.body.classList.remove('mode-floating');
        document.body.classList.add('mode-notch');
      });
    }

    // 4. Geometry Sliders
    this.bindSlider('slider-idle-width', 'label-idle-width', '--island-idle-w', 'px');
    this.bindSlider('slider-expanded-width', 'label-expanded-width', '--island-expanded-w', 'px');
    this.bindSlider('slider-corner-radius', 'label-corner-radius', '--island-radius', 'px');
    this.bindSlider('slider-top-offset', 'label-top-offset', '--island-top-offset', 'px');

    // 5. Theme Chips
    document.querySelectorAll('.theme-chip').forEach(chip => {
      chip.addEventListener('click', () => {
        soundFX.playClick();
        document.querySelectorAll('.theme-chip').forEach(c => c.classList.remove('active'));
        chip.classList.add('active');

        const theme = chip.getAttribute('data-theme');
        document.body.className = document.body.className.replace(/theme-[a-z0-9-]+/g, '');
        document.body.classList.add(theme);
      });
    });

    // 6. Wallpaper Environment Simulator
    document.querySelectorAll('.wallpaper-card').forEach(card => {
      card.addEventListener('click', () => {
        soundFX.playClick();
        document.querySelectorAll('.wallpaper-card').forEach(c => c.classList.remove('active'));
        card.classList.add('active');

        const wall = card.getAttribute('data-wallpaper');
        document.body.className = document.body.className.replace(/wallpaper-[a-z0-9-]+/g, '');
        document.body.classList.add(wall);
      });
    });

    // 7. Physics Presets
    document.querySelectorAll('.physics-preset-btn').forEach(btn => {
      btn.addEventListener('click', () => {
        soundFX.playClick();
        document.querySelectorAll('.physics-preset-btn').forEach(b => b.classList.remove('active'));
        btn.classList.add('active');

        const spring = btn.getAttribute('data-spring');
        if (this.physics) {
          this.physics.setSpringPreset(spring);
        }
      });
    });

    // 8. Toggles
    const toggleSoundFx = document.getElementById('toggle-sound-fx');
    if (toggleSoundFx) {
      toggleSoundFx.addEventListener('change', (e) => {
        soundFX.setEnabled(e.target.checked);
      });
    }

    const toggleGlow = document.getElementById('toggle-ambient-glow');
    if (toggleGlow) {
      toggleGlow.addEventListener('change', (e) => {
        const glow = document.getElementById('dynamic-ambient-glow');
        if (glow) glow.style.display = e.target.checked ? 'block' : 'none';
      });
    }
  }

  bindSlider(sliderId, labelId, cssVar, unit) {
    const slider = document.getElementById(sliderId);
    const label = document.getElementById(labelId);
    if (!slider || !label) return;

    slider.addEventListener('input', (e) => {
      const val = e.target.value;
      label.innerText = `${val}${unit}`;
      document.documentElement.style.setProperty(cssVar, `${val}${unit}`);
    });
  }
}
