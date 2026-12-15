/* ===================================================================
   SYSTEM TELEMETRY ENGINE (CPU, RAM, NETWORK & POWER MONITOR)
   =================================================================== */

export class SystemTelemetry {
  constructor() {
    this.cpuValEl = document.getElementById('val-cpu');
    this.cpuBarEl = document.getElementById('bar-cpu');
    this.ramValEl = document.getElementById('val-ram');
    this.ramBarEl = document.getElementById('bar-ram');
    this.netDownEl = document.getElementById('val-net-down');
    this.netUpEl = document.getElementById('sub-net-up');
    this.tempValEl = document.getElementById('val-temp');

    this.interval = null;
    this.baseCpu = 24;
    this.baseRam = 42;
  }

  start() {
    if (this.interval) return;
    this.interval = setInterval(this.update.bind(this), 1500);
    this.update();
  }

  stop() {
    if (this.interval) {
      clearInterval(this.interval);
      this.interval = null;
    }
  }

  update() {
    // Generate realistic fluctuating metrics
    const cpu = Math.min(95, Math.max(12, Math.floor(this.baseCpu + (Math.random() * 20 - 10))));
    const ram = Math.min(85, Math.max(35, Math.floor(this.baseRam + (Math.random() * 6 - 3))));
    const netDown = (Math.random() * 80 + 80).toFixed(1);
    const netUp = (Math.random() * 25 + 20).toFixed(1);
    const temp = Math.floor(40 + (cpu / 100) * 20);

    if (this.cpuValEl) this.cpuValEl.innerText = `${cpu}%`;
    if (this.cpuBarEl) this.cpuBarEl.style.width = `${cpu}%`;

    if (this.ramValEl) this.ramValEl.innerText = `${ram}%`;
    if (this.ramBarEl) this.ramBarEl.style.width = `${ram}%`;

    if (this.netDownEl) this.netDownEl.innerText = `↓ ${netDown} Mb/s`;
    if (this.netUpEl) this.netUpEl.innerText = `↑ ${netUp} Mb/s • Wi-Fi 6 (5GHz)`;

    if (this.tempValEl) this.tempValEl.innerText = `${temp}°C`;
  }
}
