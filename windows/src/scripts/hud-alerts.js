/* ===================================================================
   SYSTEM HUD ALERTS DISPATCHER & NOTIFICATION MANAGER
   =================================================================== */

import { soundFX } from './sound-effects.js';

export class HudAlertManager {
  constructor(islandElement, onAlertStateChange) {
    this.island = islandElement;
    this.onAlertStateChange = onAlertStateChange;
    this.alertTimer = null;
    this.currentAlert = null;
  }

  trigger(alertType) {
    if (this.alertTimer) {
      clearTimeout(this.alertTimer);
      this.alertTimer = null;
    }

    // Hide all alerts first
    document.querySelectorAll('.alert-layout').forEach(el => el.classList.add('hidden'));

    this.currentAlert = alertType;
    let duration = 2800; // ms to display HUD before collapsing

    const alertWrapper = document.getElementById('content-alert');
    if (alertWrapper) alertWrapper.classList.remove('hidden');

    if (alertType === 'volume-up' || alertType === 'volume-down') {
      const volEl = document.getElementById('alert-volume');
      const valEl = document.getElementById('alert-vol-val');
      const barEl = document.getElementById('alert-vol-bar');
      const iconEl = document.getElementById('alert-vol-icon');

      if (volEl && valEl && barEl) {
        volEl.classList.remove('hidden');
        let currentVol = parseInt(valEl.innerText) || 75;
        currentVol = alertType === 'volume-up' ? Math.min(100, currentVol + 10) : Math.max(0, currentVol - 10);
        valEl.innerText = `${currentVol}%`;
        barEl.style.width = `${currentVol}%`;
        soundFX.playClick();
      }
      this.island.className = 'dynamic-island state-alert';

    } else if (alertType === 'brightness') {
      const brightEl = document.getElementById('alert-brightness');
      const valEl = document.getElementById('alert-bright-val');
      const barEl = document.getElementById('alert-bright-bar');

      if (brightEl && valEl && barEl) {
        brightEl.classList.remove('hidden');
        valEl.innerText = `85%`;
        barEl.style.width = `85%`;
        soundFX.playClick();
      }
      this.island.className = 'dynamic-island state-alert';

    } else if (alertType === 'charging') {
      const chargeEl = document.getElementById('alert-charging');
      if (chargeEl) chargeEl.classList.remove('hidden');
      this.island.className = 'dynamic-island state-alert hero-alert anim-charging-pulse';
      soundFX.playChargingChime();
      duration = 3400;

    } else if (alertType === 'airpods') {
      const airpodsEl = document.getElementById('alert-airpods');
      if (airpodsEl) airpodsEl.classList.remove('hidden');
      this.island.className = 'dynamic-island state-alert hero-alert';
      soundFX.playAlertPing();
      duration = 3600;

    } else if (alertType === 'wifi') {
      const wifiEl = document.getElementById('alert-wifi');
      if (wifiEl) wifiEl.classList.remove('hidden');
      this.island.className = 'dynamic-island state-alert';
      soundFX.playAlertPing();

    } else if (alertType === 'caps') {
      const capsEl = document.getElementById('alert-caps');
      if (capsEl) capsEl.classList.remove('hidden');
      this.island.className = 'dynamic-island state-alert';
      soundFX.playClick();

    } else if (alertType === 'low-battery') {
      const chargeEl = document.getElementById('alert-charging');
      const subEl = document.getElementById('alert-charge-sub');
      if (chargeEl && subEl) {
        chargeEl.classList.remove('hidden');
        subEl.innerText = 'Low Battery Warning • 10% Remaining';
      }
      this.island.className = 'dynamic-island state-alert hero-alert';
      soundFX.playTimerAlarm();
      duration = 3400;
    }

    if (this.onAlertStateChange) {
      this.onAlertStateChange(true);
    }

    // Auto-dismiss HUD after duration
    this.alertTimer = setTimeout(() => {
      this.dismiss();
    }, duration);
  }

  dismiss() {
    if (this.alertTimer) {
      clearTimeout(this.alertTimer);
      this.alertTimer = null;
    }
    if (this.onAlertStateChange) {
      this.onAlertStateChange(false);
    }
  }
}
