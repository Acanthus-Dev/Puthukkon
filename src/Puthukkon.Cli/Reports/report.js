const filter = document.getElementById('filter');
filter?.addEventListener('input', () => {
  const text = filter.value.trim().toLowerCase();
  for (const rule of document.querySelectorAll('.rule')) {
    const name = rule.querySelector('summary').textContent.toLowerCase();
    let visible = 0;
    for (const row of rule.querySelectorAll('.finding')) {
      const match = name.includes(text) || row.textContent.toLowerCase().includes(text);
      row.hidden = !match;
      if (match) visible++;
    }
    rule.hidden = visible === 0;
    rule.open = text !== '' && visible > 0;
  }
});
