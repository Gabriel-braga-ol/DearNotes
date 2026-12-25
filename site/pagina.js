'use strict';

/* Menu do celular: fecha ao escolher um link ou ao tocar fora. */
const menu = document.querySelector('.menu');

document.addEventListener('click', (event) => {
  const tocouNoMenu = menu.contains(event.target);
  if (!tocouNoMenu || event.target.closest('a')) menu.open = false;
});

document.addEventListener('keydown', (event) => {
  if (event.key !== 'Escape' || !menu.open) return;
  menu.open = false;
  menu.querySelector('summary').focus();
});

/* Demonstração: alterna entre o GIF e a imagem parada. */
(() => {
  const imagem = document.querySelector('#demo img');
  const alternativa = document.querySelector('#demo source');
  const botao = document.querySelector('.demo-botao');
  const animada = imagem.getAttribute('src');
  const parada = alternativa.getAttribute('srcset');
  let tocando = !matchMedia(alternativa.media).matches;

  function atualizar() {
    // Depois do primeiro clique, vale a escolha da pessoa, não a media query.
    alternativa.remove();
    imagem.src = tocando ? animada : parada;
    rotular();
  }

  function rotular() {
    botao.textContent = tocando ? 'Pausar demonstração' : 'Ver demonstração em movimento';
  }

  botao.addEventListener('click', () => {
    tocando = !tocando;
    atualizar();
  });

  rotular();
  botao.hidden = false;
})();

/* Exemplo do Desk: segue o comportamento descrito em docs/arquitetura/desk.md. */
(() => {
  const ATRASO_AO_RECOLHER = 600;
  const DURACAO_DA_ENTRADA = 600;

  const palco = document.querySelector('#palco');
  const desk = document.querySelector('#desk');
  const faixa = document.querySelector('#desk-faixa');
  const cartas = [...desk.querySelectorAll('.carta')];
  const editor = document.querySelector('#editor');
  const titulo = document.querySelector('#editor-titulo');
  const texto = document.querySelector('#editor-texto');

  let recolhimento = 0;
  let fimDaEntrada = 0;
  let cartaAberta = null;
  let toqueSoMostra = false;

  for (const carta of cartas) {
    const pilula = document.createElement('b');
    pilula.style.setProperty('--cor', carta.style.getPropertyValue('--cor'));
    faixa.append(pilula);
  }

  function abrirLeque() {
    clearTimeout(recolhimento);
    if (desk.classList.contains('aberto')) return;

    // As cartas entram em sequência; depois disso, respondem sem atraso.
    cartas.forEach((carta, indice) => carta.style.setProperty('--entrada', indice));
    clearTimeout(fimDaEntrada);
    fimDaEntrada = setTimeout(
      () => cartas.forEach((carta) => carta.style.removeProperty('--entrada')),
      DURACAO_DA_ENTRADA);

    desk.classList.add('aberto');
    faixa.setAttribute('aria-expanded', 'true');
  }

  function recolherLeque() {
    clearTimeout(recolhimento);
    escolher(null);
    desk.classList.remove('aberto');
    faixa.setAttribute('aria-expanded', 'false');
  }

  // O leque continua aberto enquanto o mouse ou o teclado estiverem nele.
  function agendarRecolhimento() {
    clearTimeout(recolhimento);
    recolhimento = setTimeout(() => {
      if (!desk.matches(':hover') && !desk.querySelector(':focus-visible')) recolherLeque();
    }, ATRASO_AO_RECOLHER);
  }

  function escolher(escolhida) {
    cartas.forEach((carta) => carta.classList.toggle('ativa', carta === escolhida));
  }

  function abrirEditor(carta) {
    cartaAberta = carta;
    editor.style.setProperty('--cor', carta.style.getPropertyValue('--cor'));
    titulo.value = carta.querySelector('strong').textContent;
    texto.value = carta.querySelector('.corpo').textContent;
    editor.hidden = false;
    texto.focus({ preventScroll: true });
  }

  function fecharEditor() {
    editor.hidden = true;
    abrirLeque();
    cartaAberta.focus({ preventScroll: true });
    agendarRecolhimento();
  }

  faixa.addEventListener('pointerenter', (event) => {
    if (event.pointerType === 'mouse') abrirLeque();
  });

  faixa.addEventListener('click', (event) => {
    abrirLeque();
    const veioDoTeclado = event.detail === 0;
    if (veioDoTeclado) cartas[0].focus({ preventScroll: true });
  });

  desk.addEventListener('pointerenter', () => clearTimeout(recolhimento));

  desk.addEventListener('pointerleave', (event) => {
    if (event.pointerType === 'mouse') agendarRecolhimento();
  });

  desk.addEventListener('focusout', (event) => {
    if (!event.relatedTarget) agendarRecolhimento();
    else if (!desk.contains(event.relatedTarget)) recolherLeque();
  });

  palco.addEventListener('pointerdown', (event) => {
    if (!desk.contains(event.target)) recolherLeque();
  });

  cartas.forEach((carta, indice) => {
    carta.addEventListener('pointerover', (event) => {
      if (event.pointerType === 'mouse') escolher(carta);
    });

    // No toque não existe "passar por cima": o primeiro mostra, o segundo abre.
    carta.addEventListener('pointerdown', (event) => {
      toqueSoMostra = event.pointerType !== 'mouse' && !carta.classList.contains('ativa');
    });

    carta.addEventListener('focus', () => escolher(carta));

    carta.addEventListener('click', () => {
      escolher(carta);
      if (!toqueSoMostra) abrirEditor(carta);
      toqueSoMostra = false;
    });

    carta.addEventListener('keydown', (event) => {
      const passo = { ArrowDown: 1, ArrowRight: 1, ArrowUp: -1, ArrowLeft: -1 }[event.key];
      if (!passo) return;
      event.preventDefault();
      cartas[(indice + passo + cartas.length) % cartas.length].focus({ preventScroll: true });
    });
  });

  desk.addEventListener('keydown', (event) => {
    if (event.key !== 'Escape' || !desk.classList.contains('aberto')) return;
    recolherLeque();
    faixa.focus({ preventScroll: true });
  });

  titulo.addEventListener('input', () => {
    cartaAberta.querySelector('strong').textContent = titulo.value;
    cartaAberta.querySelector('.aba').textContent = titulo.value;
  });

  texto.addEventListener('input', () => {
    cartaAberta.querySelector('.corpo').textContent = texto.value;
  });

  editor.addEventListener('keydown', (event) => {
    if (event.key === 'Escape') fecharEditor();
  });

  document.querySelector('#editor-fechar').addEventListener('click', fecharEditor);
})();
