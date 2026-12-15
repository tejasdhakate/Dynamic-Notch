/* ===================================================================
   AMBIENT FOCUS & PROCEDURAL ZEN SOUNDSCAPES
   =================================================================== */

export class AmbientZenEngine {
  constructor() {
    this.audioCtx = null;
    this.nodes = {};
    this.activeSounds = new Set();
  }

  init() {
    if (!this.audioCtx) {
      const AudioContext = window.AudioContext || window.webkitAudioContext;
      this.audioCtx = new AudioContext();
    }
    if (this.audioCtx.state === 'suspended') {
      this.audioCtx.resume();
    }
  }

  toggleSound(type) {
    this.init();
    if (this.activeSounds.has(type)) {
      this.stopSound(type);
      return false;
    } else {
      this.playSound(type);
      return true;
    }
  }

  playSound(type) {
    if (this.activeSounds.has(type)) return;
    this.activeSounds.add(type);

    if (type === 'rain' || type === 'pinknoise') {
      // Create noise buffer
      const bufferSize = this.audioCtx.sampleRate * 2;
      const buffer = this.audioCtx.createBuffer(1, bufferSize, this.audioCtx.sampleRate);
      const data = buffer.getChannelData(0);

      let b0 = 0, b1 = 0, b2 = 0, b3 = 0, b4 = 0, b5 = 0, b6 = 0;
      for (let i = 0; i < bufferSize; i++) {
        const white = Math.random() * 2 - 1;
        b0 = 0.99886 * b0 + white * 0.0555179;
        b1 = 0.99332 * b1 + white * 0.0750759;
        b2 = 0.96900 * b2 + white * 0.1538520;
        b3 = 0.86650 * b3 + white * 0.3104856;
        b4 = 0.55000 * b4 + white * 0.5329522;
        b5 = -0.7616 * b5 - white * 0.0168980;
        data[i] = (b0 + b1 + b2 + b3 + b4 + b5 + b6 + white * 0.5362) * 0.11;
        b6 = white * 0.115926;
      }

      const noise = this.audioCtx.createBufferSource();
      noise.buffer = buffer;
      noise.loop = true;

      const filter = this.audioCtx.createBiquadFilter();
      filter.type = type === 'rain' ? 'lowpass' : 'bandpass';
      filter.frequency.setValueAtTime(type === 'rain' ? 800 : 400, this.audioCtx.currentTime);

      const gain = this.audioCtx.createGain();
      gain.gain.setValueAtTime(0.3, this.audioCtx.currentTime);

      noise.connect(filter);
      filter.connect(gain);
      gain.connect(this.audioCtx.destination);

      noise.start();
      this.nodes[type] = { source: noise, gain, filter };

    } else if (type === 'vinyl' || type === 'campfire') {
      // Crackle generator
      const bufferSize = this.audioCtx.sampleRate;
      const buffer = this.audioCtx.createBuffer(1, bufferSize, this.audioCtx.sampleRate);
      const data = buffer.getChannelData(0);

      for (let i = 0; i < bufferSize; i++) {
        data[i] = Math.random() > 0.994 ? (Math.random() * 2 - 1) * 0.8 : 0;
      }

      const source = this.audioCtx.createBufferSource();
      source.buffer = buffer;
      source.loop = true;

      const gain = this.audioCtx.createGain();
      gain.gain.setValueAtTime(0.4, this.audioCtx.currentTime);

      source.connect(gain);
      gain.connect(this.audioCtx.destination);

      source.start();
      this.nodes[type] = { source, gain };
    }
  }

  stopSound(type) {
    if (this.nodes[type]) {
      try {
        this.nodes[type].source.stop();
      } catch (e) {}
      delete this.nodes[type];
    }
    this.activeSounds.delete(type);
  }

  setVolume(type, val) {
    if (this.nodes[type] && this.nodes[type].gain) {
      this.nodes[type].gain.gain.setValueAtTime(parseFloat(val), this.audioCtx.currentTime);
    }
  }
}
