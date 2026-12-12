# SystemModule

`SystemModule` reads Linux `/proc` and `/sys` metrics. It is intended for
Linux and Raspberry Pi hosts.

| Member | Description |
|---|---|
| `cpuTemperature()` | CPU temperature in Celsius, or `-1` if unavailable |
| `cpuPercent()` | CPU usage percentage from a 400 ms sample |
| `memoryTotalMb()` | Total memory in megabytes |
| `memoryUsedMb()` | Used memory in megabytes |
| `processMemoryMb()` | Current process working set in megabytes |
| `diskTotalGb()` | Root disk size in gigabytes |
| `diskFreeGb()` | Free root disk space in gigabytes |
| `uptimeSeconds()` | System uptime in seconds |
