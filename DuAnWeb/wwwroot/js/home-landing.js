const phonePanels = Array.from(document.querySelectorAll("[data-phone-panel]"));
const stepButtons = Array.from(document.querySelectorAll("[data-step]"));
const stage = document.querySelector("[data-stage]");
const phone = document.querySelector("[data-phone]");
const landingHero = document.querySelector(".landing-hero");
const foodParticleCanvas = document.querySelector("[data-food-particles]");

let activeStep = 0;
let autoTimer = null;

function activateStep(index) {
    if (!phonePanels.length) return;

    activeStep = index % phonePanels.length;
    phonePanels.forEach((panel, panelIndex) => {
        panel.classList.toggle("is-active", panelIndex === activeStep);
    });
    stepButtons.forEach((button, buttonIndex) => {
        button.classList.toggle("is-active", buttonIndex === activeStep);
    });
}

function restartAutoPlay() {
    window.clearInterval(autoTimer);
    autoTimer = window.setInterval(() => activateStep(activeStep + 1), 2300);
}

stepButtons.forEach((button) => {
    button.addEventListener("click", () => {
        activateStep(Number(button.dataset.step));
        restartAutoPlay();
    });
});

restartAutoPlay();

if (stage && phone) {
    stage.addEventListener("mousemove", (event) => {
        const bounds = stage.getBoundingClientRect();
        const x = (event.clientX - bounds.left) / bounds.width - 0.5;
        const y = (event.clientY - bounds.top) / bounds.height - 0.5;
        phone.style.transform = `rotateX(${y * -6}deg) rotateY(${x * 8}deg)`;
    });

    stage.addEventListener("mouseleave", () => {
        phone.style.transform = "";
    });
}

if (landingHero && foodParticleCanvas) {
    const context = foodParticleCanvas.getContext("2d", { alpha: true });
    const imageSources = [
        "/images/menu/lau-bo-my-nam.jpg",
        "/images/menu/lau-ga-la-e.jpg",
        "/images/menu/lau-kim-chi-hai-san.jpg",
        "/images/menu/ba-chi-bo-sot-tieu-den.jpg",
        "/images/menu/ga-dui-teriyaki.jpg",
        "/images/menu/hau-nuong-pho-mai.jpg",
        "/images/menu/tom-su-nuong-bo-toi.jpg",
        "/images/menu/tra-dao-cam-sa.jpg",
        "/images/menu/nuoc-cam-tuoi.jpg",
        "/images/menu/banh-flan-caramel.jpg",
        "/images/menu/che-khuc-bach.jpg",
        "/images/menu/trai-cay-theo-mua.jpg"
    ];
    const particleImages = imageSources.map((source) => {
        const image = new Image();
        image.decoding = "async";
        image.src = source;
        return image;
    });
    const pointer = { active: false, x: 0, y: 0 };
    const particles = [];
    const particleCount = 1000;
    let canvasWidth = 0;
    let canvasHeight = 0;
    let lastFrame = performance.now();

    function seedParticles() {
        particles.length = 0;
        for (let index = 0; index < particleCount; index += 1) {
            const homeX = Math.random() * canvasWidth;
            const homeY = Math.random() * canvasHeight;
            particles.push({
                homeX,
                homeY,
                x: homeX,
                y: homeY,
                vx: (Math.random() - 0.5) * 0.18,
                vy: (Math.random() - 0.5) * 0.18,
                size: 7 + Math.random() * 13,
                alpha: 0.16 + Math.random() * 0.34,
                pull: 0.08 + Math.random() * 0.28,
                phase: Math.random() * Math.PI * 2,
                phaseSpeed: 0.008 + Math.random() * 0.018,
                image: particleImages[index % particleImages.length]
            });
        }
    }

    function resizeParticleCanvas() {
        const bounds = landingHero.getBoundingClientRect();
        const zoomRatio = landingHero.offsetWidth ? bounds.width / landingHero.offsetWidth : 1;
        canvasWidth = Math.max(1, landingHero.offsetWidth);
        canvasHeight = Math.max(1, landingHero.offsetHeight);
        const pixelRatio = Math.min(window.devicePixelRatio || 1, 1.5) * Math.max(0.5, zoomRatio);
        foodParticleCanvas.width = Math.round(canvasWidth * pixelRatio);
        foodParticleCanvas.height = Math.round(canvasHeight * pixelRatio);
        context.setTransform(pixelRatio, 0, 0, pixelRatio, 0, 0);
        pointer.x = canvasWidth * 0.65;
        pointer.y = canvasHeight * 0.42;
        seedParticles();
    }

    function updatePointer(event) {
        const bounds = landingHero.getBoundingClientRect();
        pointer.x = ((event.clientX - bounds.left) / bounds.width) * canvasWidth;
        pointer.y = ((event.clientY - bounds.top) / bounds.height) * canvasHeight;
        pointer.active = true;
        landingHero.classList.add("is-particle-focusing");
    }

    function drawParticles(now) {
        const frameScale = Math.min(2, Math.max(0.4, (now - lastFrame) / 16.67));
        lastFrame = now;
        context.clearRect(0, 0, canvasWidth, canvasHeight);
        const offsetX = pointer.active ? pointer.x - canvasWidth / 2 : 0;
        const offsetY = pointer.active ? pointer.y - canvasHeight / 2 : 0;

        particles.forEach((particle) => {
            particle.phase += particle.phaseSpeed * frameScale;
            const targetX = particle.homeX + offsetX * particle.pull;
            const targetY = particle.homeY + offsetY * particle.pull;
            particle.vx += (targetX - particle.x) * 0.0042 * frameScale;
            particle.vy += (targetY - particle.y) * 0.0042 * frameScale;
            particle.vx += Math.sin(particle.phase) * 0.006 * frameScale;
            particle.vy += Math.cos(particle.phase * 0.86) * 0.006 * frameScale;
            particle.vx *= 0.965;
            particle.vy *= 0.965;
            particle.x += particle.vx * frameScale;
            particle.y += particle.vy * frameScale;

            const size = particle.size * (pointer.active ? 1.08 : 1);
            context.globalAlpha = particle.alpha;
            if (particle.image.complete && particle.image.naturalWidth) {
                context.drawImage(particle.image, particle.x - size / 2, particle.y - size / 2, size, size);
            } else {
                context.fillStyle = "#d99a2b";
                context.fillRect(particle.x - size / 2, particle.y - size / 2, size, size);
            }
        });

        context.globalAlpha = 1;
        window.requestAnimationFrame(drawParticles);
    }

    landingHero.addEventListener("pointermove", updatePointer, { passive: true });
    landingHero.addEventListener("pointerleave", () => {
        pointer.active = false;
        landingHero.classList.remove("is-particle-focusing");
    });
    window.addEventListener("resize", resizeParticleCanvas);
    resizeParticleCanvas();
    window.requestAnimationFrame(drawParticles);
}

const revealTargets = Array.from(document.querySelectorAll(".feature-card, .below-demo"));
const revealObserver = new IntersectionObserver((entries) => {
    entries.forEach((entry) => {
        if (!entry.isIntersecting) return;
        entry.target.animate(
            [
                { opacity: 0, transform: "translateY(24px)" },
                { opacity: 1, transform: "translateY(0)" }
            ],
            {
                duration: 620,
                easing: "cubic-bezier(.2,.8,.2,1)",
                fill: "both"
            }
        );
        revealObserver.unobserve(entry.target);
    });
}, { threshold: 0.18 });

revealTargets.forEach((target) => revealObserver.observe(target));
