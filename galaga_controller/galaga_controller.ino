/*
  Galaga Embodied — Controller Firmware
  ---------------------------------------
  Board:    Arduino Uno R4 WiFi (or Minima)
  Reads:    6 buttons + KY-040 encoder (CLK/DT/SW) + FSR
  Sends:    one CSV line per loop over USB serial

  Serial protocol (one line per frame):
    L,R,U,D,P,X,E,S,F\n
  Where:
    L = Left   (D6)
    R = Right  (D2)
    U = Up     (D5)
    D = Down   (D4)
    P = Pause  (D3)
    X = Reset  (D7)
    E = encoder delta since last frame (-1, 0, +1)
    S = encoder push (D10)
    F = FSR pressure (0..1023)

  Baud: 115200
*/

// ── pin map (verified against physical build) ─────────────────
const uint8_t PIN_LEFT    = 6;
const uint8_t PIN_RIGHT   = 2;
const uint8_t PIN_UP      = 5;
const uint8_t PIN_DOWN    = 4;
const uint8_t PIN_PAUSE   = 3;
const uint8_t PIN_RESET   = 7;
const uint8_t PIN_CLK     = 8;
const uint8_t PIN_DT      = 9;
const uint8_t PIN_SW      = 10;
const uint8_t PIN_FSR     = A0;

// ── button debounce ───────────────────────────────────────────
const unsigned long DEBOUNCE_MS = 5;

struct Button {
  uint8_t  pin;
  bool     stableState;
  bool     lastReading;
  unsigned long lastChange;
};

Button buttons[6] = {
  { PIN_LEFT,  false, false, 0 },
  { PIN_RIGHT, false, false, 0 },
  { PIN_UP,    false, false, 0 },
  { PIN_DOWN,  false, false, 0 },
  { PIN_PAUSE, false, false, 0 },
  { PIN_RESET, false, false, 0 }
};

bool readButton(Button& b, unsigned long now)
{
  bool reading = (digitalRead(b.pin) == LOW);  // INPUT_PULLUP: LOW = pressed
  if (reading != b.lastReading) {
    b.lastChange  = now;
    b.lastReading = reading;
  }
  if ((now - b.lastChange) > DEBOUNCE_MS)
    b.stableState = reading;
  return b.stableState;
}

// ── encoder ───────────────────────────────────────────────────
int encoderDelta = 0;
int lastEncClk   = HIGH;

void readEncoder()
{
  int clk = digitalRead(PIN_CLK);
  if (clk != lastEncClk) {
    if (clk == LOW) {
      int dt = digitalRead(PIN_DT);
      encoderDelta += (dt == HIGH) ? 1 : -1;
    }
    lastEncClk = clk;
  }
}

// ── setup ─────────────────────────────────────────────────────
void setup()
{
  Serial.begin(115200);
  unsigned long start = millis();
  while (!Serial && (millis() - start) < 2000) {}

  for (int i = 0; i < 6; i++)
    pinMode(buttons[i].pin, INPUT_PULLUP);

  pinMode(PIN_CLK, INPUT_PULLUP);
  pinMode(PIN_DT,  INPUT_PULLUP);
  pinMode(PIN_SW,  INPUT_PULLUP);

  lastEncClk = digitalRead(PIN_CLK);
}

// ── loop ──────────────────────────────────────────────────────
void loop()
{
  unsigned long now = millis();

  readEncoder();

  bool bL = readButton(buttons[0], now);  // Left
  bool bR = readButton(buttons[1], now);  // Right
  bool bU = readButton(buttons[2], now);  // Up
  bool bD = readButton(buttons[3], now);  // Down
  bool bP = readButton(buttons[4], now);  // Pause
  bool bX = readButton(buttons[5], now);  // Reset

  bool encSw = (digitalRead(PIN_SW) == LOW);
  int  fsr   = analogRead(PIN_FSR);

  int delta    = encoderDelta;
  encoderDelta = 0;

  // Send CSV line: L,R,U,D,P,X,E,S,F
  Serial.print(bL ? 1 : 0); Serial.print(',');
  Serial.print(bR ? 1 : 0); Serial.print(',');
  Serial.print(bU ? 1 : 0); Serial.print(',');
  Serial.print(bD ? 1 : 0); Serial.print(',');
  Serial.print(bP ? 1 : 0); Serial.print(',');
  Serial.print(bX ? 1 : 0); Serial.print(',');
  Serial.print(delta);       Serial.print(',');
  Serial.print(encSw ? 1 : 0); Serial.print(',');
  Serial.println(fsr);

  delay(10);  // ~100Hz
}
