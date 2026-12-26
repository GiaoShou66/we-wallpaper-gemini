// Names and limits. The app uses the same ones.
import { readFileSync } from 'node:fs'

const plugin = JSON.parse(readFileSync(new URL('../plugin.json', import.meta.url), 'utf8'))

export const NAME = plugin.name
export const VERSION = plugin.version
export const FOLDER = '.we-wallpaper-gemini'
export const PROGRAM = 'WeWallpaperGemini.exe'
export const DOWNLOAD_PAGE = 'https://github.com/GiaoShou66/we-wallpaper-gemini/releases/latest'
export const KNOWN_SCHEMA = 1
export const LOWEST_OPACITY = 40
export const NORMAL_OPACITY = 85
export const MOST_NAMES = 200 // in one answer
