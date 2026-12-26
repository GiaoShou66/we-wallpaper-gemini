// Opens one window with the same frame as the Gemini app: Mica, and no title bar of Windows. The page is our own.
const { app, BrowserWindow } = require('electron')

app.whenReady().then(() => {
  const window = new BrowserWindow({
    x: 120,
    y: 80,
    width: 1200,
    height: 760,
    backgroundMaterial: 'mica',
    titleBarStyle: 'hidden',
    titleBarOverlay: { color: '#131314', symbolColor: '#e3e3e3', height: 40 },
  })
  window.loadFile('index.html')
})
