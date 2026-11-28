
<div align="center">

  # NEXUX-7
  ### Autonomous Windows Telemetry, Hardware Diagnostics & System Maintenance Engine

  [![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%2F%2011-0078D6?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/Bivash67/NEXUX-7)
  [![Architecture](https://img.shields.io/badge/Architecture-x64%20%7C%20Elevated-blueviolet?style=for-the-badge)](#)
  [![Telemetry](https://img.shields.io/badge/Telemetry-LibreHardwareMonitor-00C853?style=for-the-badge)](#)
  [![Package Manager](https://img.shields.io/badge/Automation-WUA%20%2B%20WinGet-00B0FF?style=for-the-badge)](#)

  **A non-invasive, multi-sensor desktop utility engineered to monitor hardware thermals, automate OS and driver updates, repair corrupted system images, and optimize storage volumes through conditional decision-gate logic.**

  [Key Features](#-key-features) • [Architecture & Decision Flow](#-architecture--decision-gate-logic) • [Interface Showcase](#-interface-showcase) • [Installation & Usage](#-installation--usage)

</div>

---

## 📖 Overview

**NEXUX-7** is an all-in-one Windows system maintenance and real-time hardware telemetry suite. Unlike traditional "one-click cleaner" tools that blindly run heavy system commands regardless of system state, NEXUX-7 operates as an **autonomous multi-sensor agent**. 

Before executing repairs, network downloads, or disk operations, NEXUX-7 runs parallel discovery probes across the Windows Update Agent (WUA) COM catalog, WinGet repositories, storage controllers, and hardware sensors—bypassing unnecessary workloads and logging every command and decision to a persistent audit trail.

---

## ✨ Key Features

### 1. Real-Time Multi-Sensor Hardware Telemetry (`System Monitor`)
Powered by **LibreHardwareMonitor**, NEXUX-7 provides live polling and historical graphing across core system components:
- **Processor (CPU):** Real-time utilization percentage, clock frequency (GHz), package temperature (°C), and live load sparklines.
- **Memory (RAM):** Active vs. available capacity breakdown, bus frequency (MHz), and DIMM thermal status.
- **Dual-GPU Telemetry:** Simultaneous monitoring for both **Dedicated GPUs** (VRAM allocation, core clock, die temperature, PWM fan speed) and **Integrated GPUs** (dynamic clock, die thermals, cooler assignment).
- **Storage, Network & Board Sensors:** Live disk read/write throughput (MB/s), SMART health verification, Ethernet down/up bandwidth graphs, motherboard thermals, system uptime/process counts, and power rail status.

### 2. Intelligent Monthly Optimization (`Command Center`)
- **System Health Scoring:** Calculates an immediate readiness score alongside pending update counters for OS/Security patches, hardware drivers, and desktop packages.
- **4-Stage Maintenance Pipeline:** Coordinates execution across four distinct phases:
  1. `01 // UPDATES` — OS, driver, and package deployment
  2. `02 // INTEGRITY` — Component store and system file verification
  3. `03 // DISK SCAN` — Volume health and file system checks
  4. `04 // OPTIMIZE` — Drive-type aware TRIM and defragmentation

### 3. Conditional Updates & System Repair (`Updates & Repair`)
Granular toggle controls let you customize every maintenance pass:
- **Windows Security & Cumulative Updates:** Interfaces directly with `Microsoft.Update.Session` COM APIs to fetch and install official patches.
- **Hardware & Chipset Driver Updates:** Scans for certified graphics, network, audio, and motherboard driver releases.
- **Desktop & Store App Upgrades:** Automates third-party and Microsoft Store software updates via `winget`.
- **Conditional System Image & File Repair:** Runs a fast, non-invasive `Dism.exe /ScanHealth` probe first—triggering deep image restoration (`RestoreHealth` / `SFC`) **only** when corruption is detected (with a manual override toggle for forced deep repairs).
- **Smart Windows Update Storage Cleanup:** Purges superseded update backups only when flagged as safe by Windows.

### 4. Drive-Aware Storage & Diagnostics (`Storage & Drives`)
- **Multi-Volume Discovery:** Automatically enumerates fixed volumes (`System.IO.DriveInfo`) with capacity metrics and media classification (SSD vs. HDD).
- **Selectable Scan Intensities:**
  - *Online Quick Scan:* Live background health verification with zero downtime.
  - *Full File System Repair:* Repairs corrupted file indexes (schedules reboot if system volume is locked).
  - *Deep Physical Surface Scan:* Sector-level inspection for hardware wear and bad blocks.
- **Media-Aware Optimization:** Automatically sends `TRIM` commands to SSDs while defragmenting file clusters on mechanical HDDs.

### 5. Persistent Audit Trail (`Telemetry & Logic`)
- **Full Transparency:** Records every executed CLI command, COM query, timestamp, execution status, and plain-English reasoning into an auto-saved disk log so you always know exactly what changed on your machine.

---

## 🧠 Architecture & Decision-Gate Logic

NEXUX-7 uses a **node-and-gate architecture** to minimize disk wear, network overhead, and execution time:

```mermaid
flowchart TD
    A([START // ELEVATED LAUNCH]) --> B[1. PARALLEL TELEMETRY DISCOVERY PROBE<br/>Scans WUA COM Catalog, WinGet Repos & Fixed Volumes]
    B --> C{Updates > 0?}
    C -- YES --> D[INSTALL QUEUED PACKAGES<br/>WUA Installer + winget upgrade --all]
    C -- NO --> E[BYPASS INSTALLERS<br/>Zero pending updates; skips network load]
    D --> F[2. NON-INVASIVE IMAGE PROBE<br/>Dism.exe /Online /Cleanup-Image /ScanHealth]
    E --> F
    F --> G{Corruption Detected?}
    G -- YES --> H[DEEP SYSTEM RESTORATION<br/>DISM RestoreHealth + SFC /scannow]
    G -- NO --> I[BYPASS REPAIR<br/>System image healthy; time saved]

```

---

## 📸 Interface Showcase

| Command Center | System Monitor |
| :---: | :---: |
| ![Command Center](https://raw.githubusercontent.com/Bivash67/NEXUS-7/main/assets/Screenshot%202026-11-28%20165215.png) | ![System Monitor](https://raw.githubusercontent.com/Bivash67/NEXUS-7/main/assets/Screenshot%202026-11-28%20165207.png) |
| *Health score, update counters, and 4-stage pipeline* | *Live CPU, RAM, iGPU/dGPU, network, and thermal graphs* |

| Updates & System Repair | Storage & Drive Diagnostics |
| :---: | :---: |
| ![Updates & Repair](https://raw.githubusercontent.com/Bivash67/NEXUS-7/main/assets/Screenshot%202026-11-28%20165225.png) | ![Storage & Drives](https://raw.githubusercontent.com/Bivash67/NEXUS-7/main/assets/Screenshot%202026-11-28%20165237.png) |
| *Modular update toggles and conditional DISM probe* | *Volume selection, scan intensity, and SSD TRIM / HDD Defrag* |

| Telemetry & Total Audit Log | About & Decision Flowchart |
| :---: | :---: |
| ![Telemetry Log](https://raw.githubusercontent.com/Bivash67/NEXUS-7/main/assets/Screenshot%202026-11-28%20165244.png) | ![Decision Flowchart](https://raw.githubusercontent.com/Bivash67/NEXUS-7/main/assets/Screenshot%202026-11-28%20165253.png) |
| *Persistent command history with execution reasoning* | *Visual node-and-gate architecture diagram* |
---

## 🚀 Installation & Usage

### Option 1: Standalone Executable (Recommended)

1. Navigate to the repository files (or [Releases](https://www.google.com/search?q=https://github.com/Bivash67/NEXUX-7/releases)) and download **`NEXUX-7.exe`** along with the required **`LibreHardwareMonitor`** dependency package.
2. Extract the archive so that the hardware sensor libraries reside in the same directory as `NEXUX-7.exe`.
3. Right-click **`NEXUX-7.exe`** and select **Run as administrator** *(Administrator privileges are required for Windows Update COM sessions, DISM/SFC probes, and disk diagnostics)*.
4. Wait for the initial discovery probes to complete (`Core Engine Online`), review your active toggles, and click **Launch Maintenance**.

### Option 2: Building from Source

1. Clone the repository:
```bash
git clone [https://github.com/Bivash67/NEXUX-7.git](https://github.com/Bivash67/NEXUX-7.git)
cd NEXUX-7

```


2. Open the solution inside the `Source Code` directory using **Visual Studio 2022+** (or the .NET SDK CLI).
3. Ensure `LibreHardwareMonitorLib` references are restored.
4. Build in **Release (x64)** configuration with the application manifest configured for `requireAdministrator`.

---

## ⚙️ System Requirements

* **OS:** Windows 10 (Version 1903+) or Windows 11 (x64)
* **Privileges:** Local Administrator rights (required for WUA, WinGet, DISM, and Drive Diagnostics)
* **Dependencies:** `LibreHardwareMonitorLib` (included in repository) & Windows Package Manager (`winget`)

---

## 🛡️ Safety & Transparency

* **No Blind Deletions:** NEXUX-7 never deletes personal user files, browser profiles, or registry keys.
* **Read-Only Discovery:** Initial scans strictly query system state without modifying OS files until you explicitly click **Launch Maintenance**.
* **Full Command Visibility:** Every underlying command (`winget`, `Microsoft.Update.Session`, `Dism.exe`, `DriveInfo`) is exposed directly in the UI and saved in the audit log.

---
