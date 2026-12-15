/* ===================================================================
   CANVAS EQUALIZER & AUDIO WAVEFORM VISUALIZER
   =================================================================== */

export class AudioVisualizer {
  constructor(compactCanvasId, expandedCanvasId, audioEngine) {
    this.compactCanvas = document.getElementById(compactCanvasId);
    this.expandedCanvas = document.getElementById(expandedCanvasId);
    this.audioEngine = audioEngine;
    
    this.compactCtx = this.compactCanvas ? this.compactCanvas.getContext('2d') : null;
    this.expandedCtx = this.expandedCanvas ? this.expandedCanvas.getContext('2d') : null;
    
    this.animId = null;
    this.phase = 0;
  }

  start() {
    if (!this.animId) {
      this.render = this.render.bind(this);
      this.render();
    }
  }

  stop() {
    if (this.animId) {
      cancelAnimationFrame(this.animId);
      this.animId = null;
    }
  }

  render() {
    this.animId = requestAnimationFrame(this.render);
    this.phase += 0.08;

    const isPlaying = this.audioEngine ? this.audioEngine.isPlaying : true;

    // 1. Compact Audio Canvas (3 tiny green/cyan equalizer bars)
    if (this.compactCtx && this.compactCanvas) {
      const ctx = this.compactCtx;
      const w = this.compactCanvas.width;
      const h = this.compactCanvas.height;
      ctx.clearRect(0, 0, w, h);

      const numBars = 4;
      const barWidth = 3;
      const gap = 3;
      const totalWidth = (numBars * barWidth) + ((numBars - 1) * gap);
      const startX = (w - totalWidth) / 2;

      for (let i = 0; i < numBars; i++) {
        let barHeight = isPlaying 
          ? 3 + Math.abs(Math.sin(this.phase + i * 0.9)) * (h - 4)
          : 3;
        
        const x = startX + i * (barWidth + gap);
        const y = (h - barHeight) / 2;

        const grad = ctx.createLinearGradient(0, y, 0, y + barHeight);
        grad.addColorStop(0, '#30d158');
        grad.addColorStop(1, '#0a84ff');

        ctx.fillStyle = grad;
        ctx.beginPath();
        ctx.roundRect(x, y, barWidth, barHeight, 1.5);
        ctx.fill();
      }
    }

    // 2. Expanded Media Canvas (10 dynamic frequency bars)
    if (this.expandedCtx && this.expandedCanvas) {
      const ctx = this.expandedCtx;
      const w = this.expandedCanvas.width;
      const h = this.expandedCanvas.height;
      ctx.clearRect(0, 0, w, h);

      const numBars = 10;
      const barWidth = 4;
      const gap = 4;
      const totalWidth = (numBars * barWidth) + ((numBars - 1) * gap);
      const startX = (w - totalWidth) / 2;

      for (let i = 0; i < numBars; i++) {
        let barHeight = isPlaying 
          ? 4 + (Math.sin(this.phase * 1.2 + i * 0.7) * 0.5 + 0.5) * (h - 6)
          : 4;

        const x = startX + i * (barWidth + gap);
        const y = h - barHeight;

        const grad = ctx.createLinearGradient(0, y, 0, h);
        grad.addColorStop(0, '#bf5af2');
        grad.addColorStop(0.5, '#0a84ff');
        grad.addColorStop(1, '#30d158');

        ctx.fillStyle = grad;
        ctx.beginPath();
        ctx.roundRect(x, y, barWidth, barHeight, 2);
        ctx.fill();
      }
    }
  }
}
