import { useEffect, useRef } from 'react';

interface Particle {
  x: number;
  y: number;
  vx: number;
  vy: number;
  radius: number;
  alpha: number;
  phase: number;
  kind: 'firefly' | 'petal';
  color: string;
  angle: number;
}

const GLOW = '216, 232, 40';
const CREAM = '248, 232, 168';

/**
 * Luciérnagas y pétalos lentos de fondo (24 a 36). No capturan clics ni tapan contenido.
 * Se detienen con prefers-reduced-motion y cuando la pestaña no está visible.
 */
export function AmbientBackground() {
  const canvasRef = useRef<HTMLCanvasElement>(null);

  useEffect(() => {
    const canvas = canvasRef.current;
    const context = canvas?.getContext('2d');
    if (!canvas || !context) {
      return;
    }

    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    let width = 0;
    let height = 0;
    let frame = 0;
    let particles: Particle[] = [];

    const resize = () => {
      const pixelRatio = Math.min(window.devicePixelRatio || 1, 2);
      width = window.innerWidth;
      height = window.innerHeight;
      canvas.width = Math.round(width * pixelRatio);
      canvas.height = Math.round(height * pixelRatio);
      context.setTransform(pixelRatio, 0, 0, pixelRatio, 0, 0);
      const count = width < 640 ? 24 : 36;
      particles = Array.from({ length: count }, () => createParticle(width, height));
    };

    const draw = () => {
      context.clearRect(0, 0, width, height);
      for (const particle of particles) {
        moveParticle(particle, width, height);
        drawParticle(context, particle);
      }
      frame = requestAnimationFrame(draw);
    };

    const stop = () => {
      cancelAnimationFrame(frame);
      frame = 0;
    };

    const start = () => {
      if (frame === 0 && !reducedMotion.matches && !document.hidden) {
        frame = requestAnimationFrame(draw);
      }
    };

    const onMotionPreference = () => {
      if (reducedMotion.matches) {
        stop();
        context.clearRect(0, 0, width, height);
      } else {
        start();
      }
    };

    const onVisibility = () => (document.hidden ? stop() : start());

    resize();
    start();
    window.addEventListener('resize', resize);
    document.addEventListener('visibilitychange', onVisibility);
    reducedMotion.addEventListener('change', onMotionPreference);

    return () => {
      stop();
      window.removeEventListener('resize', resize);
      document.removeEventListener('visibilitychange', onVisibility);
      reducedMotion.removeEventListener('change', onMotionPreference);
    };
  }, []);

  return <canvas ref={canvasRef} aria-hidden className="pointer-events-none fixed inset-0 -z-10 h-full w-full" />;
}

function createParticle(width: number, height: number): Particle {
  const isPetal = Math.random() < 0.3;
  return {
    x: Math.random() * width,
    y: Math.random() * height,
    vx: (Math.random() - 0.5) * 0.12,
    vy: isPetal ? 0.04 + Math.random() * 0.08 : -(0.03 + Math.random() * 0.1),
    radius: isPetal ? 2.4 + Math.random() * 2 : 0.8 + Math.random() * 1.4,
    alpha: isPetal ? 0.1 + Math.random() * 0.12 : 0.18 + Math.random() * 0.22,
    phase: Math.random() * Math.PI * 2,
    kind: isPetal ? 'petal' : 'firefly',
    color: isPetal || Math.random() < 0.7 ? GLOW : CREAM,
    angle: Math.random() * Math.PI,
  };
}

function moveParticle(particle: Particle, width: number, height: number) {
  particle.x += particle.vx;
  particle.y += particle.vy;
  particle.phase += 0.015;
  particle.angle += 0.002;

  if (particle.y < -10) particle.y = height + 10;
  if (particle.y > height + 10) particle.y = -10;
  if (particle.x < -10) particle.x = width + 10;
  if (particle.x > width + 10) particle.x = -10;
}

function drawParticle(context: CanvasRenderingContext2D, particle: Particle) {
  const alpha = particle.alpha * (0.6 + 0.4 * Math.sin(particle.phase));
  context.beginPath();

  if (particle.kind === 'petal') {
    context.ellipse(particle.x, particle.y, particle.radius * 1.8, particle.radius, particle.angle, 0, Math.PI * 2);
    context.fillStyle = `rgba(${particle.color}, ${alpha})`;
    context.fill();
    return;
  }

  const glow = context.createRadialGradient(particle.x, particle.y, 0, particle.x, particle.y, particle.radius * 4);
  glow.addColorStop(0, `rgba(${particle.color}, ${alpha})`);
  glow.addColorStop(1, `rgba(${particle.color}, 0)`);
  context.arc(particle.x, particle.y, particle.radius * 4, 0, Math.PI * 2);
  context.fillStyle = glow;
  context.fill();
}
