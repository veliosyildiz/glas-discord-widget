-- DiscordWidget.exe schreibt discord.txt und ruft Neu() bzw. Reden('0101') auf. Bis 8 Leute Liste, darueber Kacheln.
local datei, st, anz, kachel = nil, '', 0, false
local K, G0, GS = 1, 68, 68 -- Massstab und Kachelraster, die grosse Fassung setzt eigene Werte
local leer = { AUS = 'Discord ist aus', ID = 'noch nicht eingerichtet', NEU = 'Sprachchannel anzeigen?', WARTE = 'bitte in Discord bestätigen', FREI = 'in keinem Channel' }
local function set(k, v) SKIN:Bang('!SetVariable', k, tostring(v)) end
local function rede(i, an, da)
  set('R' .. i, an and 1 or 0) set('Q' .. i, an and not kachel and 1 or 0) set('AA' .. i, not da and 0 or an and 255 or 205) set('NA' .. i, not da and 0 or an and 255 or 190)
end
local function malen() SKIN:Bang('!UpdateMeter', '*') SKIN:Bang('!Redraw') end
local function lies()
  local f = io.open(datei, 'rb') local s = f and f:read('*a') or '' if f then f:close() end
  local z, titel, sv, c = {}, 'Discord', '', '0' st = 'AUS'
  for l in s:gmatch('[^\r\n]+') do z[#z + 1] = l end
  if z[1] then local a, k, v, n = z[1]:match('^(%u+)\t([^\t]*)\t([^\t]*)\t(%d+)') if a then st, sv, c = a, v, n if a == 'AN' then titel = k end end end
  local n = st == 'AN' and math.min(#z - 1, 16) or 0 kachel = n > 8
  for i = 1, 16 do
    local na, b, m, r = '', '', '0', '0' if i <= n then na, b, m, r = z[i + 1]:match('^([^\t]*)\t([^\t]*)\t(%d)\t(%d)') na = na or '' end
    local ic = m == '2' and '[\\xE74F]' or m == '1' and '[\\xF781]' or ''
    set('N' .. i, kachel and '' or na) set('K' .. i, kachel and na or '') set('B' .. i, b or '') set('M' .. i, kachel and '' or ic) set('U' .. i, kachel and ic or '') set('MA' .. i, kachel and ic ~= '' and 235 or 0)
    if kachel then set('X' .. i, G0 + ((i - 1) % 4) * GS) set('Y' .. i, 20 + (102 + math.floor((i - 1) / 4) * 94) * K) set('S' .. i, 46 * K) else set('X' .. i, 20 + 42 * K) set('Y' .. i, 20 + (98 + (i > 8 and 0 or (i - 1) * 47)) * K) set('S' .. i, 34 * K) end
    rede(i, r == '1', i <= n)
  end
  anz = n set('Titel', titel) set('Info', st == 'AN' and (sv ~= '' and sv .. '  ·  ' or '') .. c or 'Sprachchannel')
  set('Leer', st == 'AN' and '' or leer[st] or '') set('LeerA', st == 'AN' and 0 or 255) set('Knopf', st == 'NEU' and 'Verbinden' or '') set('KnopfA', st == 'NEU' and 1 or 0)
end
function Initialize() datei = SELF:GetOption('Datei') K = tonumber(SELF:GetOption('K')) or 1 G0 = tonumber(SELF:GetOption('G0')) or 68 GS = tonumber(SELF:GetOption('GS')) or 68 lies() end
function Update() return 0 end
function Neu() lies() malen() end
function Reden(s) for i = 1, anz do rede(i, s:sub(i, i) == '1', true) end SKIN:Bang('!UpdateMeterGroup', 'Rede') SKIN:Bang('!Redraw') end
function Klick()
  if st == 'NEU' then local f = io.open(SELF:GetOption('Ruf'), 'wb') if f then f:write('1') f:close() end st = 'WARTE' set('Leer', leer.WARTE) set('Knopf', '') set('KnopfA', 0) malen()
  elseif st ~= 'ID' and st ~= 'WARTE' then SKIN:Bang('["discord://"]') end
end
