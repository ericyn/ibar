// Run before player initialization. Leave the HTML controls usable if WebView2 cannot load Fluent.
(() => {
  const tags = ['fluent-button','fluent-toggle-button','fluent-text-input','fluent-slider']
  if (!window.Fluent || !tags.every(t => customElements.get(t))) return
  Fluent.setTheme({
    fontFamilyBase: '"Segoe UI Variable","Segoe UI",sans-serif',
    fontWeightRegular: '400', fontWeightSemibold: '600', borderRadiusCircular: '50%',
    colorNeutralForeground1: '#f7f6f7', colorNeutralForeground4: '#aaa9af',
    colorNeutralBackground1: '#202023', colorNeutralStroke1: '#ffffff10',
    colorNeutralStrokeAccessible: '#ffffff30', colorTransparentBackground: 'transparent',
    colorCompoundBrandBackground: '#eee', colorCompoundBrandBackgroundHover: '#fff',
    colorCompoundBrandBackgroundPressed: '#eee', colorCompoundBrandStroke: 'transparent',
    colorStrokeFocus2: 'var(--accent)', colorStrokeFocus1: 'transparent',
    durationFaster: '0ms', durationNormal: '0ms', durationUltraFast: '0ms'
  })
  const toggles = ['shuffle','repeat','mute','panel','expand']
  const controls = [...document.querySelectorAll('button,input:not(#browse)')].map(old => {
    const tag = old.id === 'q' ? tags[2] : old.type === 'range' ? tags[3] :
        toggles.includes(old.id) ? tags[1] : tags[0]
    const control = document.createElement(tag)
    for (const attr of old.attributes) {
      if (attr.name === 'type' && old.type === 'range') continue
      control.setAttribute(attr.name,attr.value)
    }
    if (old.title) control.setAttribute('aria-label',old.title)
    if (tag === tags[3]) {
      const thumb = document.createElement('span')
      thumb.slot = 'thumb'
      control.append(thumb)
    }
    return [old,control]
  })
  for (const [old,control] of controls) {
    control.append(...old.childNodes)
    old.replaceWith(control)
  }
  const q = document.getElementById('q')
  q.shadowRoot?.querySelector('input')?.setAttribute('aria-label',q.getAttribute('aria-label'))
  window.playerFluent = true
})()

