/* ===================================================================
   PHYSICS & INTERACTIVE GESTURE ENGINE
   =================================================================== */

import { soundFX } from './sound-effects.js';

export class PhysicsEngine {
  constructor(islandElement, onStateChange, onActivityCycle) {
    this.island = islandElement;
    this.onStateChange = onStateChange;
    this.onActivityCycle = onActivityCycle;

    this.isDragging = false;
    this.startY = 0;
    this.startX = 0;
    this.currentDeltaY = 0;
    this.currentDeltaX = 0;
    
    this.enableStretch = true;
    this.bindEvents();
  }

  bindEvents() {
    this.island.addEventListener('pointerdown', this.onPointerDown.bind(this));
    window.addEventListener('pointermove', this.onPointerMove.bind(this));
    window.addEventListener('pointerup', this.onPointerUp.bind(this));
  }

  onPointerDown(e) {
    // Avoid dragging when clicking buttons, inputs or sliders
    if (['BUTTON', 'INPUT', 'A', 'I', 'SPAN'].includes(e.target.tagName) && e.target.closest('button, input, .timeline-bar-wrapper')) {
      return;
    }

    this.isDragging = true;
    this.startY = e.clientY;
    this.startX = e.clientX;
    this.currentDeltaY = 0;
    this.currentDeltaX = 0;
    this.island.style.transition = 'none';
  }

  onPointerMove(e) {
    if (!this.isDragging || !this.enableStretch) return;

    this.currentDeltaY = e.clientY - this.startY;
    this.currentDeltaX = e.clientX - this.startX;

    // Apply drag resistance (damping factor 0.35)
    const stretchY = Math.max(-20, this.currentDeltaY * 0.35);
    const stretchX = this.currentDeltaX * 0.2;

    const scaleY = 1 + stretchY * 0.003;
    const scaleX = 1 - stretchY * 0.0015;

    this.island.style.transform = `translate(${stretchX}px, ${stretchY}px) scale(${scaleX}, ${scaleY})`;
  }

  onPointerUp(e) {
    if (!this.isDragging) return;
    this.isDragging = false;

    // Restore smooth spring transition
    this.island.style.transition = '';
    this.island.style.transform = '';

    const deltaY = this.currentDeltaY;
    const deltaX = this.currentDeltaX;

    // 1. Vertical Swipes
    if (deltaY > 40) {
      // Swipe down: Expand
      soundFX.playPop();
      if (this.onStateChange) this.onStateChange('expand');
    } else if (deltaY < -30) {
      // Swipe up: Collapse
      soundFX.playClick();
      if (this.onStateChange) this.onStateChange('collapse');
    }

    // 2. Horizontal Swipes (Cycle Activity)
    if (Math.abs(deltaX) > 50 && Math.abs(deltaX) > Math.abs(deltaY)) {
      soundFX.playClick();
      if (this.onActivityCycle) {
        this.onActivityCycle(deltaX > 0 ? 'next' : 'prev');
      }
    }

    // Trigger elastic jelly squash animation
    this.island.classList.remove('anim-squash');
    void this.island.offsetWidth; // Trigger reflow
    this.island.classList.add('anim-squash');
  }

  setSpringPreset(presetClass) {
    const root = document.documentElement;
    if (presetClass === 'spring-elastic') {
      root.style.setProperty('--current-spring', 'cubic-bezier(0.175, 0.885, 0.32, 1.275)');
      root.style.setProperty('--spring-duration', '0.52s');
    } else if (presetClass === 'spring-smooth') {
      root.style.setProperty('--current-spring', 'cubic-bezier(0.16, 1, 0.3, 1)');
      root.style.setProperty('--spring-duration', '0.6s');
    } else if (presetClass === 'spring-snappy') {
      root.style.setProperty('--current-spring', 'cubic-bezier(0.2, 0.9, 0.1, 1.05)');
      root.style.setProperty('--spring-duration', '0.35s');
    } else if (presetClass === 'spring-bouncy') {
      root.style.setProperty('--current-spring', 'cubic-bezier(0.34, 1.56, 0.64, 1)');
      root.style.setProperty('--spring-duration', '0.55s');
    }
  }
}
