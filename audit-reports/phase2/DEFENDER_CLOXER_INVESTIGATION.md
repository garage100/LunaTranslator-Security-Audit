# Defender Trojan:Win32/Cloxer investigation

## Two distinct evidence identities

| Evidence | Known facts |
|---|---|
| User-reported Microsoft Defender event | Trojan:Win32/Cloxer, threat ID 2147726362, 30 November 2026, resource basename LunaTranslator_x64.zip, ActionSuccess=True, DidThreatExecute=False, ThreatStatusErrorCode=0, CleaningActionID=3, AMProductVersion=4.18.26100.4. |
| Independently acquired official ZIP | GitHub asset ID 803892260, version v12.1.4.3, 66,864,162 bytes, SHA-256 1544b7a8d5fe78e208e67604b01d7f0345215909de9dfbe945cb93510bf44ef6, release published 28 November 2026. |

The record indicates that Defender reported successful remediation and did not record execution of the threat. It does not supply the quarantined archive bytes, a measured digest, a nested execution path or a detection rule explanation. A matching basename does not make the observed user object byte-identical to the release. Defender's public threat encyclopedia describes Cloxer broadly and does not provide a rule suitable for identifying this archive or any member. [Microsoft threat entry](https://www.microsoft.com/en-us/wdsi/threats/malware-encyclopedia-description?Name=Trojan%3AWin32%2FCloxer) · [Threat detection record schema](https://learn.microsoft.com/en-us/previous-versions/windows/desktop/defender/msft-mpthreatdetection) · [Official asset metadata](https://api.github.com/repos/HIllya51/LunaTranslator/releases/assets/803892260)

## Public reports by hash

Public searches used the exact ZIP SHA-256, the standard launcher SHA-256, the curl DLL and Magpie.Core.exe hashes, and LunaTranslator with the Cloxer indicator. A public listing referenced the exact ZIP digest and linked to VirusTotal. It did not provide independently verifiable scan results. The read-only VirusTotal report URL for the exact ZIP did not yield a verifiable engine table in the available public view. No accessible, reliable public endpoint supplied a Defender engine result tied to this exact ZIP or a specific released member. An absent public result is not an engine count or a clean verdict. No sample was submitted. [VirusTotal hash lookup](https://www.virustotal.com/gui/file/1544b7a8d5fe78e208e67604b01d7f0345215909de9dfbe945cb93510bf44ef6)

## What the artifact evidence changes

| Hypothesis | Static evidence | Confidence |
|---|---|---|
| The current official package contains security-sensitive behavior that could influence a heuristic | The x86/x64 helper imports include process access, remote memory operations and remote thread creation. Two separate locale helper families contain related process APIs. Phase 1 attributed these application and compatibility paths to intentional features. This is a plausible signal class with no Defender rule link. | High on imported functionality, low on attribution |
| A supply-chain discrepancy caused the detection | Most selected first-party PEs match both the upstream signed CI output and the release ZIP. Many third-party bytes matched their publisher packages. Selected unsigned legacy components, generated helpers, LECommonLibrary.dll and historic archives still leave provenance gaps. None was identified as an anomalous Defender-positive file by observed evidence. | High on matches, unknown for the trigger |
| The user downloaded a different or modified object with the same filename | The user object and hash are absent. The official ZIP identity is strong, but no same-byte comparison can be made. | High on limitation, unknown on identity |
| Defender detected a specific nested ZIP member | The alert's resource naming alone does not specify a member. All released archive members were enumerated and hashed. No documented engine trace ties the detection to an inner file. | Unknown |

**Conclusion.** The evidence is insufficient to confirm malware or call the alert a false positive. It establishes the official archive's identity and several component provenance relationships. It does not determine what Defender matched on the user's device. Preserve Defender's remediation state and use the hash and event evidence requirements in the Phase 3 recommendations for any follow-up. [Binary report](BINARY_ANALYSIS_REPORT.md) · [Open items](UNRESOLVED_FINDINGS.md)
