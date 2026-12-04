const form = document.querySelector('#contact-form');
form?.addEventListener('submit', event => {
  event.preventDefault();
  if (!form.reportValidity()) return;
  const data = new FormData(form);
  const subject = 'Contacto SchoolGether — ' + String(data.get('school') || '').trim();
  const body = ['Nome: ' + data.get('name'), 'E-mail: ' + data.get('email'), 'Instituição: ' + data.get('school'), '', String(data.get('message') || '')].join('\r\n');
  const link = document.createElement('a');
  link.href = 'mailto:saguilearn@gmail.com?subject=' + encodeURIComponent(subject) + '&body=' + encodeURIComponent(body);
  link.click();
  document.querySelector('#contact-status').textContent = 'Mensagem preparada no seu programa de correio. Confirme aí o envio; se não abrir, escreva para saguilearn@gmail.com.';
});
