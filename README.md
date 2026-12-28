# ParelVR SDK

The SDK for making ParelVR content in Unity: avatars, worlds, and world scripts written in VoltCS.

**New here? Read [Your first world](https://docs-parelvr.parelllc.com/creators/quickstart/)**: from an empty Unity
project to a world your friends can walk around in, in about 15 minutes. Every guide is on the
[ParelVR docs](https://docs-parelvr.parelllc.com/), also under **ParelVR SDK > Help > Documentation** in Unity.

## Requirements

Unity 6 (6000.0 or newer; the SDK recommends 6000.7.1f1, the version ParelVR itself is built with).

## Install

**From a tarball (recommended, no Git needed)**: download `com.parelvrsdk.pvr-<version>.tgz` from the releases,
then Window > Package Manager > + > Install package from tarball, and pick the file. Keep the file where it is:
the project points at it.

**From Git** (Window > Package Manager > + > Install package from git URL):

```
https://github.com/ParelVR/ParelVR-SDK.git
```

This needs Git installed (https://git-scm.com/downloads). If Unity says *No 'git' executable was found*,
install Git, then close and reopen Unity Hub and Unity so they see it, or use the tarball above instead.

**From a .unitypackage**: download `ParelVR-SDK-<version>.unitypackage` from the releases and use
Assets > Import Package > Custom Package.

A **ParelVR SDK** menu appears at the top of Unity. **ParelVR SDK > Show Control Panel** signs you in, checks your
avatar or world, builds it and uploads it.

## Guides

| You want to | Read |
|---|---|
| Make your first world | [Your first world](https://docs-parelvr.parelllc.com/creators/quickstart/) |
| Set up and upload an avatar | [Set up an avatar](https://docs-parelvr.parelllc.com/creators/avatar-setup/) |
| Script buttons, doors and games | [Your first script](https://docs-parelvr.parelllc.com/scripting/volt-first-script/) |
| Make sound behave like the real thing | [3D audio](https://docs-parelvr.parelllc.com/creators/spatial-audio/) |
| Bring content from another platform | [Auto Port](https://docs-parelvr.parelllc.com/creators/auto-port/) |
| Reach Quest players | [Platforms](https://docs-parelvr.parelllc.com/creators/platforms/) |
| See what changed | [CHANGELOG.md](CHANGELOG.md) |

## World scripts in one minute

1. **ParelVR SDK > Volt > Create Volt Script** makes a script that derives from `VoltBehaviour`.
2. Put it on an object in your world scene and press Play: the script runs in the Volt simulator.
3. **ParelVR SDK > Show Control Panel**: sign in, then press **Build & Publish** on the Builder tab. The scripts are
   compiled, built and uploaded together with the world.

## What is inside

| Folder | Contents |
|---|---|
| `Runtime/` | Components you put on avatars and worlds |
| `Editor/` | The ParelVR control panel (sign in, build, upload) and the editor tools |
| `Rendering/` | ParelVR Rendering (PVRP): the ParelVR shader library (incl. Subsurface and Layered Lit), URP / HDRP conversion with volumetric fog, baked decals and post-processing, no-pink fallbacks, compatibility reports |
| `Volt/` | VoltCS tooling and the in-editor simulator |
| `Assemblies/` | The Volt runtime and the ParelVR scripting API |
| `API/` | The API registry this SDK was built with |
| `Compiler/` | The VoltCS compiler |
