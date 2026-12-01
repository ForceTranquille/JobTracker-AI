// Applique le thème mémorisé avant le premier rendu (évite un flash clair → sombre).
// Fichier séparé plutôt que script en ligne : la politique de sécurité du contenu (CSP) n'autorise que les
// scripts de la même origine.
try {
  var t = localStorage.getItem('jobtracker.theme');
  if (t === 'clair') document.documentElement.setAttribute('data-theme', 'light');
  if (t === 'sombre') document.documentElement.setAttribute('data-theme', 'dark');
} catch (e) {}
