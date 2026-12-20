# AI-Powered SOC Dashboard (UI)

A modern, dark-themed **Security Operations Center (SOC) Dashboard** built with **.NET 8 WPF** and the **MVVM** architecture. This repository contains the desktop frontend designed to visualize live network telemetry, security alerts, incident investigations, and AI-driven anomaly detections.

---

## Key Features

- **SOC Overview:** Real-time connection status, packet counters, live KPIs, pipeline component health monitoring, network activity charts, and security posture gauge.
- **Network Monitoring:** Live packet capture controls, interface selection, granular packet/flow counters, incoming vs. outgoing traffic visualization, and a Flow Inspection Panel isolating flow metadata.
- **Alerts & Detection:** Unified triage queue with severity distribution, search/filtering, CSV export, and an Alert Evidence Drawer detailing trigger rules and verification status.
- **Incident Investigation:** Human-in-the-loop investigation workspace with 6 dedicated tabs (`Overview`, `Related Alerts`, `Network Flows`, `Timeline`, `Evidence`, `Notes`), status tracking, and report generation.
- **AI Analysis:** Live display of model predictions (e.g., anomaly scores, confidence levels, classifications), detection explanations, AI vs. Rules comparison, and validation benchmarks.
- **SIEM & Reports:** Historical analytics views (`24h`, `7d`, `30d`), central event search, correlated event clusters, and report export (`PDF`/`CSV`).

---

## Tech Stack

- **Framework:** .NET 8 (WPF)
- **Architecture:** MVVM (Model-View-ViewModel)
- **UI/UX:** Custom Dark SOC Theme (`DarkSocTheme.xaml`)
- **Communication:** Async/Await REST API integration (compatible with local Python FastAPI backend)
- **Modes:** Seamless switching between `DEMO MODE` and `LIVE BACKEND MODE`

---

## Getting Started

1. Clone this repository:
   ```bash
   git clone [https://github.com/Mohammad-deep/AI-SOC-Dashboard-UI.git](https://github.com/Mohammad-deep/AI-SOC-Dashboard-UI.git)
