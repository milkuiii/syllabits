/** @type {import('tailwindcss').Config} */
module.exports = {
  darkMode: 'class', content: ['./**/*.razor', './**/*.cs', './wwwroot/index.html'],
  theme: { extend: {
    colors: { brand: { 50:'#F3EEFD',100:'#E4D9FA',200:'#D3C2F5',300:'#BCA2ED',400:'#A47EE5',500:'#9163E0',600:'#7042C1',700:'#57309D',800:'#422477',900:'#2B1850',950:'#170C2C' }, ink: { 950:'#17121F',700:'#4E4659',500:'#6E6678' } },
    fontFamily: { sans: ['Poppins','ui-sans-serif','system-ui','sans-serif'] }, borderRadius: { '4xl':'2rem' },
    boxShadow: { soft:'0 24px 70px rgba(61, 34, 112, .15)', card:'0 12px 32px rgba(55, 35, 90, .09)' }
  } }, plugins: []
};
