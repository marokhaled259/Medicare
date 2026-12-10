"""Browser smoke on a disposable CI demo, never production data."""
import os
from playwright.sync_api import sync_playwright, expect

BASE = "https://localhost:7190"

def login(page, email):
    page.goto(BASE + "/Account/Login", wait_until="domcontentloaded")
    page.locator('input[name="Email"]').fill(email)
    page.locator('input[name="Password"]').fill(os.environ["DemoData__Password"])
    page.locator('button[type="submit"].auth-go').click()
    page.wait_for_url(lambda url: "/Account/Login" not in url)
    expect(page.locator("#mcAcb")).to_be_visible()

def check_width(page):
    page.wait_for_load_state("domcontentloaded")
    assert page.evaluate("document.documentElement.scrollWidth <= window.innerWidth + 2"), "Horizontal overflow"

with sync_playwright() as p:
    browser = p.chromium.launch()
    # HTTPS certificate exception is only for the fixed disposable localhost server.
    desktop = browser.new_context(ignore_https_errors=True, viewport={"width": 1280, "height": 900})
    page = desktop.new_page()
    page.goto(BASE, wait_until="domcontentloaded")
    check_width(page)
    mobile = browser.new_context(ignore_https_errors=True, viewport={"width": 390, "height": 844}, is_mobile=True, has_touch=True)
    m = mobile.new_page()
    m.goto(BASE, wait_until="domcontentloaded")
    check_width(m)
    m.goto(BASE + "/Account/Login", wait_until="domcontentloaded")
    check_width(m)
    toggle = m.locator("[data-theme-toggle]").first
    expect(toggle).to_be_visible()
    toggle.click()
    expect(m.locator("html")).to_have_attribute("data-bs-theme", "dark")
    expect(toggle).to_have_attribute("aria-pressed", "true")
    m.reload(wait_until="domcontentloaded")
    expect(m.locator("html")).to_have_attribute("data-bs-theme", "dark")
    toggle.click()
    expect(m.locator("html")).to_have_attribute("data-bs-theme", "light")
    print("PASS desktop/mobile widths and theme persistence")
    mobile.close()
    # Independent authenticated browser sessions.
    login(page, "doctor1@medicare-demo.test")
    page.goto(BASE + "/Doctor/Dashboard", wait_until="domcontentloaded")
    page.wait_for_function("typeof window.signalR !== 'undefined'")
    # Use the same client library and user identity as the real page. Await actual server event.
    page.evaluate("""async () => {
      window.ciEvents = [];
      window.ciConnection = new signalR.HubConnectionBuilder().withUrl('/hubs/notifications').build();
      window.ciConnection.on('ReceiveNotification', data => window.ciEvents.push(data));
      await window.ciConnection.start();
    }""")
    patient_context = browser.new_context(ignore_https_errors=True, viewport={"width": 1280, "height": 900})
    patient = patient_context.new_page()
    login(patient, "patient@medicare-demo.test")
    patient.goto(BASE + "/Booking#book", wait_until="domcontentloaded")
    patient.locator("#doctor").select_option(label=patient.locator("#doctor option").filter(has_text="Demo Dr. Alex Morgan").first.inner_text())
    patient.locator('label[for="day-2"]').click()
    available = patient.locator("#slotsBox input[name=time]:not([disabled])").first
    available.wait_for(state="attached")
    slot_id = available.get_attribute("id")
    patient.locator('label[for="' + slot_id + '"]').click()
    patient.locator("#reason").fill("Synthetic CI booking")
    patient.locator("#confirmBtn").click()
    expect(patient.locator("#msg .alert-success")).to_be_visible(timeout=20000)
    page.wait_for_function("window.ciEvents.length > 0", timeout=20000)
    print("PASS booking and real SignalR event between authenticated sessions")
    page.evaluate("window.ciConnection.stop()")
    patient_context.close()
    desktop.close()
    browser.close()
