function initializeCeresTheme() {
  document.body.classList.toggle('ceres-home-page', Boolean(document.querySelector('.ceres-home')))
  initializeCopyButtons()
  initializeSectionTracking()
}

function initializeCopyButtons() {
  document.querySelectorAll('[data-copy]').forEach((button) => {
    button.addEventListener('click', async () => {
      const command = button.closest('[data-command]')?.querySelector('code')?.textContent?.trim()
      if (!command) return
      const label = button.getAttribute('aria-label')
      await navigator.clipboard.writeText(command)
      button.classList.add('is-copied')
      button.setAttribute('aria-label', 'Copied')
      window.setTimeout(() => {
        button.classList.remove('is-copied')
        button.setAttribute('aria-label', label)
      }, 1400)
    })
  })
}

// Marks the section being read in the "In this article" list, which DocFX renders without an active state.
function initializeSectionTracking() {
  const headings = [...document.querySelectorAll('article h2[id], article h3[id]')]
  if (!headings.length || !document.querySelector('#affix')) return

  let frame = 0
  const update = () => {
    frame = 0
    const atEnd = window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 2
    const passed = headings.filter((heading) => heading.getBoundingClientRect().top < 120)
    const links = [...document.querySelectorAll('#affix a')]
    const ids = (atEnd ? headings : passed).map((heading) => `#${heading.id}`)
    const current = links.filter((link) => ids.includes(link.getAttribute('href'))).pop() ?? links[0]
    links.forEach((link) => link.classList.toggle('is-current', link === current))
  }
  const schedule = () => { frame ||= window.requestAnimationFrame(update) }
  window.addEventListener('scroll', schedule, { passive: true })
  new MutationObserver(schedule).observe(document.querySelector('#affix'), { childList: true, subtree: true })
  schedule()
}

if (document.readyState === 'loading') {
  document.addEventListener('DOMContentLoaded', initializeCeresTheme, { once: true })
} else {
  initializeCeresTheme()
}

export default {
  defaultTheme: 'auto',
  showLightbox: () => true,
  iconLinks: [
    {
      icon: 'github',
      href: 'https://github.com/AkiKurisu/Ceres',
      title: 'GitHub'
    }
  ]
}
