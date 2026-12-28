# Changelog

## 1.35.0 (2026-12-28)

**These start working in ParelVR with the next game update:** the Advanced Avatar Descriptor, the Motion Bones changes
(World Collision and the fixes), and the Tracking Control, Pose Space and eye changes. You can set them up now; until
the update is out, players see your avatar without them.

- **Choose how the Meta / Standalone VR version is made.** The Builders now offer Upload and Converted. With Upload the
  version you build is the one headsets load first. With Converted, ParelVR makes the headset version from your PC
  version after you publish, and nothing is built for headsets on your computer.
- **Sharper avatar textures on headsets.** When an avatar's headset version has to be made smaller, its textures now
  keep a minimum size. If it still doesn't fit, the message says so and gives the triangle count.
- **Props and portal frames are always built for PC and Quest.** The "Build the Quest version too" switch is gone:
  every Build & Publish makes both versions. Unity needs the Android Build Support module for it; the Builder says so
  before it starts.
- **Trailers work on Linux.** The world trailer is no longer imported as a Unity video, which Unity on Linux cannot do
  for MP4 (H.264). **Choose file…** in **Trailer & Gallery** copies it to `Assets/ParelVR World Page/Trailer~`, which
  Unity leaves alone, and publishing sends the file as it is. Trailers set before this keep working.

### Advanced Avatar Descriptor

- **New optional component: ParelVR Advanced Avatar Descriptor.** It goes next to the Avatar Descriptor, which works as
  before. Its settings come in sections, and each section is an asset several avatars can share (Create > ParelVR >
  Avatars > Advanced). Every setting starts on the game's value; switch Override on to set your own. Per section,
  settings left on the game's value either follow the game's later changes or keep the values from when you uploaded.
- **Body IK**: 43 settings for how the body follows in VR (spine, steps, feet, walking in the room, arms and
  shoulders), with full-body trackers (shoulders, chest and hip turn, keeping hands out of the chest, elbows, knees,
  tracked legs handing over to the walk animation, how far a tracker may be from its bone at calibration) and on
  desktop (jump blends).
- **Size and proportions**: the avatar's starting size (as uploaded, the player's height, or a set eye height; a size
  the player picks still wins), and arms that move in proportion to the avatar's arm length instead of the hands
  staying on the controllers.
- **Extra tracker points**: up to 8 bones outside the humanoid rig (a tail, wings, a prop) that a spare full-body
  tracker drives. Everyone sees them move.
- **Head and neck**: how the chest and body turn with the head in VR, how far the head looks past the feet before
  the body comes round, the desktop look's chest and neck shares, and up to 8 extra neck bones (long necks, snakes)
  that curve with the look on everyone's screen.
- **Rotation limits**: bend, side and twist ranges per humanoid bone from the spine to the toes and the jaw (one
  setting can cover both sides), the VR body's wrist and forearm limits, and how far each finger opens, closes and
  spreads.
- **Twist bones and corrective shapes**: extra bones along a limb that take a share of its twist, and joint angles
  that drive a blend shape or a helper bone from a start angle to a full angle. Everyone sees them.
- **Hands and fingers**: where each hand sits on the controller, finger speed, your own hand shape for each gesture
  made with a controller and for holding a pickup, the thresholds for reading gestures from tracked fingers, and up to
  8 custom gestures (GestureLeft and GestureRight 8 to 15). Players on an older version see custom gestures as
  Neutral.
- **Walking**: your own clips for 23 slots of the game's locomotion (idle, walk, run, crouch, crawl, hop, falls,
  landings; a custom Base layer still wins), how fast the walk blend follows the stick, easing for the turning speed,
  playback speed of the moving clips, the falling pose's delay, the walk lean kept in VR, the VR crouch thresholds,
  desktop turning steps, a seat offset, footstep sounds (step, run, jump and landing lists, volume, distance, pitch
  variation) that every client plays from what it already gets, and feet that follow uneven ground (off by default).
- **Idle Motion**: breathing that everyone sees (rate, chest and shoulders, an optional blend shape, settling while
  talking; your hands stay on the controllers) and weight shifts while standing still in VR. Both off by default.
- **Lip Sync & Face**: the quietest and loudest voice that moves the mouth, opening and closing times, a strength for
  each sound lip sync hears (A, I, U, E, O, S), sound shapes (blend shapes on any mesh that a sound moves in place of
  its viseme), the jaw bone opening together with viseme blend shapes, a jaw response curve and each sound's jaw
  share. Face tracking rows map avatar parameters from apps such as VRCFaceTracking (`v2/JawOpen`, any folder in front)
  straight onto blend shapes, found by name, with a strength each and no FX layer; add the parameters to your
  Expression Parameters, synced. While LipTrackingActive (or the parameter you name) is on, lip sync and the jaw wait.
- **Eyes & Blinking**: 29 settings. With Eye Look: how far the Left/Right and Up/Down poses turn, looking at faces
  (how near, how far off centre, how often and how long at no and at full Confidence), wandering (hold and speed at no
  and at full Excitement, the pull to the middle), each eye straying on its own, the eyes turning in toward a near face
  from each eye point, and how far the eyelids follow the eyes. For every avatar: blink timing for blink shapes and for
  eyelid bones (shortest and longest gap, closing and opening time), double blinks, and eye tracking's limits,
  smoothing and which eyelids it closes.
- **Points & Anchors**: eye points, the mouth point (where the voice comes from), the face point (where cameras focus
  and other avatars' eyes look) and a grab point per hand (Motion Bone grabbers), each a bone and an offset; extra eyes
  (bones that look along with the eyes, each with its own five rotations); a nameplate lift; and up to 32 named anchors
  that world scripts can use once a later Volt API adds them.
- **Colliders & Contacts**: each of the 14 standard collider slots can take a sphere, capsule or box shape and extra
  tags, and switch its contact, Motion Bone push and haptics on or off (its size and place stay the Avatar
  Descriptor's). Up to 32 added colliders on the thumbs, hips, chest, upper chest, neck, upper arms, forearms, upper
  and lower legs, or any bone (tails, wings, ears), laid along the bone or placed by hand, with standard tags from
  general to specific (`Arm`, `ArmL`, `UpperArm`, `UpperArmL`; `Finger`, `FingerL`, `FingerThumb`, `FingerThumbL`;
  `Torso` on the chest parts). Who may touch (everyone, friends, only me, nobody) limits other avatars setting off
  your Contact Receivers and grabbing or posing your Motion Bones; world contacts are never limited. Added contacts
  and Motion Bone colliders count toward the performance rank.
- **Appearance & Visibility**: part rows (an object and everything below it) seen by everyone, only you or only
  others, left out of your own view (the shadow stays) or out of mirrors, photos, portals and pedestals, with their
  shadow in your view as a shadow-only copy (hair and hats under the head) or none; one lighting anchor for every
  renderer; bounds padding for skinned meshes; your own plain material per renderer slot for viewers whose Shield turns
  Shaders off (use one of the game's shaders, listed in `ParelAvatarAppearance.GameShaders`); and a humanoid preview
  clip avatar pedestals play in place of the game's idle.
- **Parameters & Apps**: how fast synced floats ease on other players' screens (game 12/s, 0 jumps) and floats that
  always jump; seven extra built-in switches, written on your client as ordinary parameters you add to the Expression
  Parameters (synced to share them): `HeadPitch` and `HeadYaw`, `HandLeftToHead`, `HandRightToHead` and `HandToHand`,
  `LookingAtPlayer`, `TouchCount`, `CrouchAmount`, `EyeOpenness`, and `SoundA` to `SoundS`; which parameters world
  scripts may read and set and which RSP apps may set (every parameter, listed ones with `*` for a prefix, or none);
  and whether apps may resize the avatar.
- **Quest sections**: a section in the Quest list replaces the section of the same kind in the Meta / Standalone VR
  version only.
- **Fill from the rig**: a button on Head & Neck, Twist Bones, Points and Lip Sync that adds what it finds on the avatar
  and leaves your rows alone: the bones between the neck and the head, limb bones named twist or roll with their share
  of the twist, the mouth point from the mouth-open shape, and a face tracking row for each blend shape named like a
  VRCFaceTracking Unified Expressions shape (`v2/` parameters, two-way ones on the right side).
- **Clips at their own speed**: give a Walking clip the speed it was made for (metres per second) and the upload plays
  a retimed copy at the game's speed for its slot, so the feet don't slide. Walk preview plays a clip in the Scene view
  over a floor moving at the game's speed and reads the speed a clip was made for off its feet.
- **Scene view shows** on Appearance: see the avatar as your own view, others or your mirrors and photos draw it.
- Each section's inspector lists its conflicts. To reuse a whole setup on other avatars, use the Preset button on the
  component's header; sections are assets several avatars can share.
- **Tracking Control and Temporary Pose Space now work in VR.** Head, Hands, Hip and Feet set to Animation now reach
  the body IK, and Pose Space moves the view in VR. This changes avatars without the Advanced Descriptor too.
- **Eye tracking and animated eyes now show, and others see them.** Eye tracking from external apps turns the eyes
  after animation (before, the animation put them back), Eye Look follows it and leaves Tracking Control's animated
  eyes alone, and other players see tracked and animated eyes and animated blinking instead of their own wander. This
  changes avatars without the Advanced Descriptor too.

### Control Panel

- **Pointing a scene at another world loads that world's details.** After Content Manager > Use in This Scene, the
  Builder kept the first world's name, description, tags and content warnings in its form, and the next publish wrote
  them over the other world. The form now loads the world the scene points at.
- **An update no longer replaces details that had not loaded.** When a world's or avatar's details could not be
  fetched (a connection problem as the panel opened), the form stayed on its defaults, and publishing an update or
  Save Details sent those: the name, description, visibility, tags and content warnings on ParelVR were replaced. The
  SDK now loads them first, and sends nothing when it can't.
- **A world update keeps the world's visibility.** Every update set the world back to Public. The Builder now shows
  the visibility under World Info: new worlds are Public, an update keeps what the world has.
- **Avatars set to Selected Users stay that way.** The Builder and the Content Manager showed such an avatar as
  Private, and the next publish made it Private. Its own visibility is now a fourth choice, kept unless you pick
  another.
- **World thumbnails.** A PNG file is converted to the JPEG the world's picture is stored as (it went up as a PNG
  labelled JPEG), very large files are made smaller, the Builder shows the picture the world already has, and the
  Content Manager shows a new picture right after it is uploaded.
- **Credits and store that were not saved are named in the result.** A publish whose credits or store were turned
  down said only "published"; the reason was in the Console. The dialog now says so and points at Save Details.
- **Save Details needs no clean build check.** An avatar's Save Details refused in Play Mode and while the
  Validations list had errors, though it builds nothing. Detaching an avatar's Blueprint ID keeps what is typed in
  the form, as it does for worlds.
- **The 2FA step survives a tab switch.** Looking at another tab while typing the code went back to the password.
- **Wrong project type? Switch from the Builder.** A new project shows the world tabs. The "set up your scene" card
  of each Builder now has a button to switch to the other project type, and Settings says what the type changes:
  which tabs show and what Scan Now checks, nothing in your scenes or assets.
- **World Roles and Permissions.** Save now shows that it saved, changes not yet saved are flagged, and Refresh
  worlds keeps the roles on screen with the world they belong to (after the list changed order, Save could write one
  world's roles to another).
- **Messages that say what happened.** A failed request reads "Could not reach ParelVR (...)" or "ParelVR's server is
  not answering right now (502)" instead of Unity's raw error or "Request failed (502)". A failed Feedback ticket no
  longer says ParelVR Support could not be reached when it was.
- **Text that was out of date.** The world Builder's Platforms section said ParelVR's servers convert the Meta /
  Standalone VR version even when it was built on your PC. It now says what your choice does. Remove SDK said it removes the sign-in; the
  sign-in is kept on the computer for your other projects. Monetization named `Transaction_Successful`; scripts use
  `VoltEconomy.Owns`, `VoltEconomy.Purchase` and `OnPurchaseCompleted`. ParelVR SDK > Volt > Build & Upload pointed
  at a "Worlds tab"; it opens the Builder. An HDRP world was told it runs on HDRP in ParelVR; ParelVR draws every
  world with URP, and the checks now say what that does to an HDRP or Built-in world in one place.
- **On Linux, worlds say Windows, not PC.** The switch dialog explains that worlds are built for Windows, the version
  every PC player loads, on Linux too.
- **Less noise.** The world list, world details and uploads no longer print their full JSON to the Console. The
  empty `ParelVR.SDK.Validation` assembly is gone, so Unity stops warning about it on every compile. The leftover
  menu item ParelVR SDK > Test Build World (Fase 4) is gone; ParelVR SDK > Volt > Build World does the same.
- **The session is only ended by a refused sign-in.** Any error from the session check (a 403, a 404 from a server
  that lacks the route) signed the SDK out. Only a refused ticket does now.

### Build & Test

- **Test avatars built on Linux now show up in the Linux game.** Build & Test, the Avatars tab's folder button and
  ParelVR SDK > Utilities > Open Test Avatars Folder used the Windows folder on every system. On Linux they now use the
  game's own folder, `~/.config/unity3d/Parel LLC/ParelVR/SDKTestAvatars`.

### Motion Bones

- **World Collision.** A new Motion Bone option, off by default: the bones rest on and slide along the world's own
  colliders (floors, walls, tables, props, Terrain). Each bone turns about its parent to stay out and keeps its
  length, so a tail lies along the floor instead of bending into it, even past its Limit. A tip can't cross a thin or
  one-sided surface between steps, and the middle of a long bone can't sink into an edge. A bone whose parent is too
  deep in a wall to reach out follows its parent, so a chain never stays caught on the near side, and a bone left
  behind a one-sided floor comes back. Moving colliders (lifts, doors) are met where they are at each step. Players,
  avatars, triggers and the chain's own avatar never count. It counts toward the performance rank as its own line
  (bones with World Collision: Excellent up to 8, Good 32, Medium 64, Poor 128; Quest 0, 8, 16, 32). New on
  `ParelMotionBoneSystem`: `WorldLayers`, `WorldCollisionDistance`, `MaxWorldChecksPerFrame` (2000; when the chains
  would need more, the nearest ones get the world for that frame) and `WorldChecksLastFrame`.
- **A chain read again keeps its rest pose.** A Motion Bone reads its chain again when a bone in it is destroyed (an
  outfit toggle), on Rebuild and after an error. It took that moment's swing as the rest pose, so the chain hung bent
  from then on. The bones now go back to their original pose first.
- **Paused frames hold the pose.** In a frame with no time (time scale 0, a paused editor) Motion Bones showed their
  rest pose; they now keep showing the pose they were in.
- **A Motion Bone stopped after repeated errors rests in its original pose** instead of freezing mid-swing.
- **A Motion Bone inside another one's chain swings with it.** A braid inside hair now always runs before the hair, so
  the hair's swing carries it. The order they were added decided before, and in avatars where the braid ran after the
  hair it pointed as if the hair had not moved.
- **Bone counts match what moves.** The inspector, the Builder and the performance rank counted every transform under
  the root: Ignore Transforms, bones another Motion Bone moves, and more than the 256 that are simulated. They now
  count the chain as it is simulated, so a rank can only get better.
- **Parameters reach a replaced avatar runtime.** When the component that receives `_IsGrabbed`, `_Angle` and the
  others was destroyed and replaced, Motion Bones went on writing to the destroyed one. They now find the new one and
  send it every value once.
- **The hidden Avatar Dynamics object goes when Play Mode ends.** It was made with DontSave, which Unity never
  destroys on leaving Play Mode, so it stayed in the editor and in later Play sessions.

## 1.34.1 (2026-12-24)

- **Visibility when you publish a prop or portal frame.** The Builder has a **Visibility** section above
  **Build & Publish**. **Public** (the default) puts the item on the Market as part of publishing, free, once staff
  approve it; republishing keeps the price set in Content Manager. **Private** keeps it off the Market for only you.
  Before, a published item stayed off the Market until you listed it in Content Manager.

## 1.34.0 (2026-12-24)

### Market items (new)

- **Others projects.** Next to World and Avatar, the project picker has **Others**, with **Props** or **Cosmetics**.
  Props are yours to carry into any world, like the camera. Cosmetics are worn; the first one is the portal frame,
  the ring around every portal you drop.
- **Prop API.** `ParelPropDescriptor` (how it's held, what happens when you let go, gravity, throwing),
  `ParelPropGrip`, `ParelPropAction` (trigger, shared with everyone or not, cooldown) and `ParelPropEffect` (objects,
  sounds, particles, Animator, lights). **ParelVR > Props > New Prop** makes a starter prop.
- **Portal frame API and template.** `ParelPortalFrame` takes spinning parts, glow and the portal's colour every
  frame. **ParelVR > Cosmetics** has a measured blueprint (front and side views, metres and centimetres),
  measurements drawn in the Scene view, an OBJ template for Blender and other modelling tools, and a starter frame.
- **Build, publish and list.** The Builder checks the item (size, triangles, the doorway kept clear, depth), builds
  PC and Quest, and publishes it with a picture. Content Manager lists your items and lets you list, price, unlist or
  delete them. Free listings are open to everyone. Any price needs ParelVR+, and staff check every new item and
  build before it goes on sale.
- **Sell avatars.** Each avatar in Content Manager has **Market listing...** (needs ParelVR+). A paid avatar must be
  Private, so only buyers can wear it.

### World Achievements (new)

- **ParelVR SDK > World > Create World Achievements** lists a world's achievements (name, description, picture,
  counted goal, secret). Scripts use `VoltAchievements.Unlock`, `AddProgress`, `SetProgress`, `IsUnlocked` and the
  `OnAchievementUnlocked` / `OnAchievementsLoaded` events. Press **K** in the simulator to see them.
- These are **Volt API 1.8**: a world whose scripts use them needs a ParelVR version with API 1.8 to run its scripts.

### Volt

- **Scripts ask only for the Volt API they use.** Every compiled script used to be marked with the newest API in the
  SDK, so each new SDK made every world it built need the newest ParelVR to run its scripts. Now a script is marked
  with the newest API it actually calls or listens to, and worlds that stay with older calls keep working everywhere.

### World page

- **Trailer & Gallery.** A new section in the world's info: an MP4 (H.264) or WebM trailer up to 95 MB and up to 8
  pictures, shown as the strip under the world's big picture (the trailer first, then the pictures). Sent with every
  publish.
- **Shop pictures.** Subscription tiers and in-game products each take a picture for their card in the Shop.

### Projects

- **Avatars get Import Project too.** Every avatar publish now saves the avatar's scene and prefab, with everything
  they use, and uploads them. The avatar's **Import Project** button brings them back into this Unity project,
  alongside what is already there.
- **Import Project needs ParelVR+.** Your world or avatar project is still saved with every publish, so it's there
  whenever you have ParelVR+.

### Portals

- **Scale Travellers** (on by default): when the linked portal is a different size, players and props come out
  bigger or smaller by the same amount, as big as the view showed them. Go into a small portal and out of one four
  times bigger, and you are four times bigger. Off: they keep their own size.
- **Movement Follows Size** (0 to 1): how much a player's walking, running, flying, jumping, falling and step height
  follow the size a portal gives them. 1: they move as they always do at any size. 0: the same speeds and heights in
  metres at any size.
- **Local Portal In / Out can be live windows.** New hook `ParelVRPortalHooks.CreateLocalPortal` lets the game draw
  each end as a window into the other and move players and Rigidbody props through it. A window is entered and left
  by its front only; Two Way means the Out leads back to its In, so nothing bounces between two windows on one wall.
  The editor's simulator keeps the move-on-crossing behaviour.

### Motion Bones

- **`ParelMotionBone.Carry(Matrix4x4)` and `ParelMotionBoneSystem.Carry(Transform root, Matrix4x4)`.** Use these for
  an avatar that is moved and turned in one go with nothing in between, such as through a portal. The chains go with
  it and keep their swing. Without them the move reads as a teleport, and the chains start again from the animated
  pose.

### 3D audio

- **A new or swapped 3D Audio Rooms Settings asset takes effect at once.** Changing the settings asset on a 3D Audio
  Raycast in Rooms mode points the found rooms at it, so its Hearing While Playing values apply without finding the
  rooms again.

## 1.33.0 (2026-12-17)

### Volt Property Sync (new)

- **Keep any setting the same for everyone, with no script.** Add **Volt Property Sync** (**Add Component > ParelVR >
  Volt > Volt Property Sync**) and list the properties to share. For each one, pick the component and type the
  property or field name: `intensity` or `color` on a Light, `speed` on an Animator, `enabled` on any component, or
  `active` on a Transform for whether its object is on. Numbers, on/off values, vectors, rotations, colours and text
  all work.
- The object's owner (the instance master unless a script takes ownership) decides the values and everyone else
  follows. People who join later get the current values.
- **Smooth** eases numbers, vectors and colours to a new value instead of jumping. **Send Rate** sets how many times
  a second the owner sends changes (1 to 30, 10 by default).

## 1.32.0 (2026-12-13)

### 3D audio

- **Sound Preset.** 3D Audio Raycast Zone and Single Object start with a **Sound Preset**: **Realistic** (like real
  life), **Gentle** (walls let more through, softer echoes, sound carries further between rooms) or **Heavy** (walls
  block more, stronger echoes). It sets Wall Strength, Quietest Behind Walls, Echo Amount and Room Leak; change one of
  them by hand and it shows **Custom**.
- **3D Audio Rooms Settings.** One asset holds every value the room finding and the hearing use, in nine groups from
  how high players step and jump to how sound blends at doorways. Each group says when to change it, and every value
  you changed has a button that puts it back. Press **New** next to the zone's new **Rooms Settings** field, or use
  **Assets > Create > ParelVR > 3D Audio Rooms Settings**. Several zones and worlds can share one; without one, the
  defaults are used. **Hearing while playing** takes effect at once, even in Play mode; the other groups the next time
  rooms are found.
- **Every way in at once.** A sound in another room now reaches you through every doorway and window that leads to
  you, each by its own way round, instead of only the nearest.
- **Like The World** (Single Object): the sound hears exactly like the world's own sounds, with the settings of the
  zone round it and the rooms where there are rooms. ParelVR's portals and avatar pedestals use it, so they sound like
  part of your world.
- **Rooms echo by how closed they are.** A hall with a wide entrance echoes less than a shut room of the same size, and
  the Debugger's room labels show how closed each room is. Build the world again to get it; rooms found by 1.31.0
  still work.
- **Rooms are found more like you would call them.**
  - Only air players can reach counts: where they walk, step and jump. Shut pockets inside walls and props are left
    out.
  - Eaves, porches and covered walkways with open sides are outdoors, and so is the air over a drop beside a roofed
    walkway. A hut behind its doorway and an alcove off a hall stay rooms.
  - Each doorway is one opening that fits its gap, also where doorways are close together or at an angle.
- **Fixes**
  - A Single Object's **Sound Size** now changes while playing.
  - The room echo stays on the world's sound channel, so **World Volume** turns it down, even while a player talks or
    a portal hums nearby.

### Docs

- The README points to the guides on the [ParelVR docs](https://docs-parelvr.parelllc.com/), and the
  [3D audio guide](https://docs-parelvr.parelllc.com/creators/spatial-audio/) there is rewritten: a two-minute quick
  start, what to change when rooms come out wrong, and every setting.
- The Package Manager no longer lists a Starter Scripts sample that was not there.

## 1.31.0 (2026-12-11)

### 3D Audio Rooms (new)

- **Rooms hearing mode.** 3D Audio Raycast Zone and Single Object have a new **Hearing** setting. **Raycast** (the
  default, as before) sends rays from your ears as you move. **Rooms** works out the world's rooms, doorways and walls
  when the world is built; while playing, a sound fills its room and flows on through doorways and walls into the
  next, with no rays at all. A sound in another room arrives three ways: round through the open doorways (later, by
  the longer way), straight through the wall the two rooms share, and as that room's echo reaching yours (**Room
  Leak**, 1 = like real life). Where no rooms were found, a sound uses Raycast.
- **Player Voices** (Zone, on by default): players' voices inside a Rooms zone follow the rooms too.
- **3D Audio Opening** goes on the moving part of a door, window or hatch (its hinge or slider). Sound passes as far as
  it is open (how far it has turned or slid since the build, or Open Amount from an animation or a script), and
  through the door itself, by what it is made of (3D Audio Raycast Material), for the rest. Build the world with it
  closed.
- **3D Audio Room** (optional): everything inside its box is one room. Tick **Outdoors** for courtyards and other open
  air (no room echo).
- **Rooms are found on every world build** (every scene of the world), or from **ParelVR SDK > 3D Audio Rooms > Find
  Rooms Now**. About a thousand points of the playable space each send a thousand rays, and the places that hear the
  same are grouped into rooms, so rooms of any shape are found, not only boxes. The result is
  `<Scene>_AudioRooms.asset` next to the scene. The Zone only needs to cover where people listen: walls, floors and
  roofs beyond it still count.
- **Bake Bass With Waves** (optional, off by default) also simulates each indoor room's bass as waves, so low sounds
  bend round doorways and fill rooms the way they really do. It adds about 12 s per small room to the build.
- **ParelVR SDK > 3D Audio Rooms > Debugger** shows what was found in the Scene view: room shapes, openings, doors,
  shared walls and live sounds, coloured by type, echo time, size, absorption, wall loss or door state, with a legend
  and a room list.

### 3D Audio Raycast

- **The strongest wall sets the muffling.** A ray's loss multiplied every collider it crossed, so a wall and a chair
  took the middle pitches down 40 dB and layered walls went silent. Now the strongest wall on each ray sets it, things
  smaller than a door barely block, and the new **Quietest Behind Walls** (default -36 dB for middle pitches; lows
  lose less, highs more) keeps buildings leaking sound like real ones.

## 1.30.1 (2026-12-06)

### Volt simulator

- **A world with no scripts gets its player again.** A world scene with no Volt script on any object made the
  simulator throw while starting (the Volt Console reached for scripts that were not there), so play mode had no
  stand-in player at all: "The simulator could not start" and then "The stand-in player could not spawn".

## 1.30.0 (2026-11-27)

### Motion Bones

- **Same motion at every frame rate.** Motion Bones now simulate at a fixed 60 Hz, the rate Pull, Spring / Momentum,
  Stiffness and Gravity are defined at, and frames between steps show the pose between the last two steps (in each
  parent's space, so the chain still follows this frame's pose exactly). Before, the step followed the frame
  length and Pull acted as a spring that got stiffer the shorter the step: about 1.5x at 90 fps, 2x in a 60 fps
  editor and several times in an uncapped one, so the editor and the headset never matched. Measured on a shaken
  chain: 45 / 60 / 72 / 90 / 120 / 144 fps now stay within 0.7-3.7 mm of 300 fps (before: 6-27 mm on a 120 mm swing).
- **Ignore Other Motion Bones** (new, on by default, carried over when porting). A Motion Bone leaves any other
  Motion Bone starting below it, and the bones that one moves, alone. Before, both simulated those bones and fought
  over them every frame.
- **Gravity Falloff** takes that share of Gravity off while a bone's rest is turned the way it was when the chain
  was built (standing normally), and lets it back in as the rest turns away (head tilted, lying down). Falloff 1
  leaves a modelled pose alone when standing, whichever way it points. Before, it only faded gravity on bones that
  already hung down.
- **1.1 Gravity** is how far the rest turns toward the ground (Gravity 0.5 = half way from the modelled direction to
  straight down; negative = up), and Pull takes the bones there, so Gravity needs Pull. 1.0 Gravity still pushes.
- **1.1 Stiffness** keeps that share of a bone in the direction it had the step before (turning with its parent).
  1.0 Stiffness still keeps bones within a distance of their rest.
- **Stretch & Squish:** 1.0 bones only change length when grabbed. In 1.1, Stretch Motion is the share of the
  stretch / squish that motion asks for, and colliders may stretch / squish up to Max Stretch / Max Squish.
- **Is Animated** off now ignores animation on the root bone too, except a humanoid root (Head, Chest...), which
  keeps following animation and IK.
- **Grab Movement** 0 brings a grabbed bone to the hand at Pull's pace, 1 puts it there at once.
- Limit None no longer stops bones at 120°; only a bone turning straight back through its parent (170°) is held.
- The limit cone is taken from the parent at each step's moment, so bones are not shown past their limit while the
  parent turns.

## 1.29.3 (2026-11-27)

### World post-processing

- **Worlds keep their project's post-processing on upload.** The project's Default Volume Profile (Project
  Settings > Graphics > URP / HDRP) is now read straight from the graphics settings when a world uploads. Before,
  the SDK asked the volume system for it, which only knows the profile once the pipeline has drawn a frame, so a
  world uploaded right after opening the project or switching pipeline went up without its project-wide post.
  The upload log now warns when no default profile can be found.

## 1.29.2 (2026-11-27)

### Local Portal In / Out

- **Lay them in the floor like a hole.** Turn a Local Portal In or Out so its blue line points up and it lies in
  the floor: stepping onto it drops the player in, and they come out of the other end standing (on a floor Out,
  at the foot of a wall Out facing out of it, or dropping out of a ceiling Out). Before, a doorway laid flat was
  still checked as if it stood upright, so the player walked or fell straight through it. Walls and ceilings work
  too. The opening is where its gizmo shows it: its foot at the object, its height along the object's up.
- **Props go through.** Props with a Rigidbody now go through Local Portals (Objects Pass, on by default),
  keeping their speed turned the way the Out faces, instead of hitting the floor or wall behind them. A box set
  down on a floor doorway drops in, a ball thrown at a wall doorway flies out of a floor one, and a ball dropped
  between two floor doorways bounces between them at the same height trip after trip. Held props go through once
  let go.
- **Two Way works both ways.** With Two Way on, walking (or stepping) into the Out brings the player and props
  back out of the In, and either side of each doorway can be walked into. Before, Two Way only let the In be
  entered from behind, and the Out was never a way in. A player who comes out onto a floor doorway is not sent
  back until they step off it.

### Volt simulator

- **Local Portals work in play mode.** The simulator never connected Local Portal In / Out, so the editor player
  walked through them with a warning. It now moves the player through them as ParelVR does.

## 1.29.1 (2026-11-26)

### Motion Bones

- **Bones trail and settle instead of wobbling on.** 1.29.0 made Spring keep a bone's swing for up to a second, so
  tails and ears wobbled in place like jello, and most of the avatar's walking was still taken off the bones, so
  they looked stiff. Spring / Momentum is now the share of a bone's swing kept from one 60 Hz step to the next, the
  same at any frame rate, and movement drags on the bones: they trail while the avatar walks, turns or moves its
  head, swing past rest when it stops, bounce once or twice and settle (0.2 to 0.6 s on a tested avatar's ears,
  tail and chest, at 90, 72 and 45 fps). Immobile takes movement off exactly as set, so Immobile 0 bones feel
  walking fully and Immobile 1 bones not at all. Angle limits still hold on every frame.

### Volt simulator

- **Head Motion Bones behave in first person.** To hide the head from your own view the simulator shrank it for
  the whole frame, so Motion Bones on the head (ears, hair) ran at a ten-thousandth of their size and flew about
  in mirrors. The head is now hidden only while your own view draws, as in ParelVR, and mirrors show it as before.

## 1.29.0 (2026-11-26)

### Motion Bones

- **Angle limits hold.** A hard head shake used to throw bones far past their limit (ears limited to 25° swung
  past 100°) and leave them there. Checked against an avatar's real ear setup: no frame passes the limit now, at
  90, 72 and 45 fps.
- **Is Animated works when nothing animates the bones.** Every frame, before animation runs, Motion Bones now put
  their bones back in their original pose, so animation lands on a clean pose and the rest pose is real. Before,
  Is Animated bones that no clip moves read their own last swing back as the rest pose. They drifted, ignored the
  limit and never came back after walking or shaking.
- **Multi-Child Type follows what the bones can show.** Ignore: the children of a bone with several children stay
  where that bone holds them. They used to be simulated as free points that bones could not follow, which threw
  the chains under them (ears under a Head or Ears root) past every limit. First: the other children turn with
  the parent. Average: all children turn with the parent together.
- **Spring / Momentum is how long a bone keeps wobbling:** 0 settles with no overshoot, 0.2 in about 0.1 s,
  0.5 in about 0.4 s, 0.7 in about 0.7 s, 1 in about 1.2 s, at any frame rate. Pull sets how fast it swings back.
  Before, Pull also ate most of the swing, so even Spring 0.5 stopped in under a tenth of a second. Chains tuned
  with a high Spring now bounce longer. Lower Spring if they're too bouncy.
- **Limit Rotation turns Angle and Polar limits** (X pitch, Y roll, Z yaw, with Y along the bone). It used to do
  nothing for them. The Scene view cone now shows the exact limit used, with the Max Angle curves applied bone
  by bone, and bones that can't move get no cone.
- **Polar:** Max Angle X is the pitch (forward / back, the plane Hinge swings in), Max Angle Z is the yaw
  (sideways). They were swapped. 0 on either now locks that direction instead of leaving it free.
- The root bone is no longer reset to its original pose after animation, so a Motion Bone rooted on an animated
  bone (Head, Chest, Hips) with Is Animated off no longer freezes that bone.
- `_Angle`, `_Stretch` and `_Squish` read the first bone that moves. Under an Ignore root that was a pinned bone,
  so they never changed.
- Grabbing bends the chain only up to the nearest bone that can't move.

## 1.28.0 (2026-11-26)

### Portals of any shape

- **New component: ParelVR > World SDK > Portal.** Use it to build your own portals with the live view players walk
  through, not just the pedestal ring. Give it a surface: any mesh in any shape (a door, a crack in the floor, a hole
  in a wall). Link it to another Portal and it shows that portal's side live, in VR too. Put it on a wall, a floor, a
  ceiling, or let it stand in the air, at any angle. `GameObject > ParelVR > Portal Pair` makes two linked ones to
  start from.
- The opening takes the surface mesh's shape, worked out in the editor. An optional **Shape Mask** texture cuts it
  further (cracks, jagged holes) and gives it a glowing **Edge Glow** along the cut.
- **Players** go through keeping their speed, turned the way the far portal faces: fall into a floor portal and fly
  out of a wall one. **Props** with a rigidbody go through too, keeping their speed and spin. Two floor portals
  linked to each other bounce a dropped ball between them for ever. List the wall or floor colliders a portal sits
  in under **Pass Through** and they let things through the opening.
- Things part-way through are seen coming out of the other end. That includes a prop held half-way in, a hand
  reaching through, and other players.
- Settings: Two Sided, Players Pass, Objects Pass, Keep Momentum, Draw Within, Sharpness, Nested Color. UnityEvents:
  On Player Passed and On Object Passed.

- Portals come alive in ParelVR from its next update. Until then a world's portals show their surface as you made
  it, and nothing goes through.

### Volt API 1.7: portals

- **VoltPortal**:
  - Find portals with `VoltPortal.GetAll()`, `Get(gameObject)` or `Find(name)`.
  - Read and change the link, Enabled, Two Sided, Players / Objects Pass, Keep Momentum, Edge Glow, Nested Color and
    Draw Distance.
  - Read where it is and the opening's centre and size.
  - The portal's maths: `CarryPoint`, `CarryDirection`, `CarryRotation`, `IsInOpening`, `IsInFront`,
    `DistanceToPlane`.
  - What has gone through: `PassCount`, `LastPass`, `GetObjectsInside()`, `IsLocalPlayerReachingIn`.
  - Send things through: `Send(gameObject)` and `SendLocalPlayer()`.
- **VoltPortalPass**: everything about one trip.
  - Who: the player (`Player`, `IsLocalPlayer`) or the prop (`GameObject`, `Rigidbody`, `Name`, `Mass`, `Size`), and
    which body part went in first (`Part`: Head, LeftHand...).
  - Where: `Entrance` and `Exit` portals, enter and exit position and rotation, `Turn`, `Distance`, the crossing
    point on the opening, and whether it went in from the front.
  - How fast: enter and exit velocity, `Speed`, spin.
  - How: `WasHeld` and `IsRemote`.
  - When: `Time`, `Frame`, how many `Trips` this thing has made and the `TimeSinceLastTrip`, for clocks, counters and
    timers.
- New events on VoltBehaviour:
  - `OnPortalPassed(pass)`: every script hears it.
  - `OnPassedThroughPortal(pass)`: on the object that went through.
  - `OnPortalEntering(pass)`: part of something is through.
  - `OnPortalPulledBack(pass)`: it came back out.
- In the play-mode simulator, props and the player go through portals and the same script events fire. The live
  view through a portal is drawn in ParelVR only.

## 1.27.0 (2026-11-21)

### Meta / Standalone VR

- **The background build now has a real CPU limit that follows your PC.** It runs inside one Windows CPU cap
  shared with every shader compiler and tool it starts, so together they stay under the limit. Before, lower
  priority and half the processors still let it hold a 6-core PC at 70%. Every 2 seconds the SDK checks how
  busy the rest of your PC is and gives the build less when your editor, a game or anything else needs the CPU.
  On a laptop running on battery it is held at the Light limit. Pick the limit under Platforms >
  Background build CPU: Light (20%), Balanced (35%, the default) or Fast (70%). The status line shows the
  build's CPU use, its limit and the rest of the PC's. The Console says what the SDK found about your PC
  (processor, cores, memory, battery) when a build starts.
- **Choose how the headset version is made.** Under Platforms > Meta / Standalone VR build:
  - **Automatic** (as before): built on this PC in the background and made headset-ready. The project stays
    on Windows.
  - **Manual**: you switch the project to Android yourself (there's a Switch Project to Android / to PC
    button) and publish from there. What your Android project has is built and uploaded as it is, with no
    changes made. Publishing from Windows then uploads only the PC / PCVR version, and each platform keeps
    its last upload until you publish it again.
  - Works for worlds and avatars. Upload for someone else and avatars with protected content still use the
    automatic build.

## 1.26.3 (2026-11-21)

### Meta / Standalone VR

- **Far fewer shaders to compile for the headset.** Each URP lit pass (Lit, Shader Graph, SpeedTree) was compiled
  for every URP feature, and each feature doubled the count. The headset version now leaves out the variants of
  features a standalone headset doesn't use: soft shadows (hard shadows instead), shadows from point and spot
  lights, light cookies, light layers, reflection-probe blending and box projection, LOD cross-fade, SSAO, decals
  and Forward+. Built-in lighting passes (ForwardBase, ForwardAdd, Deferred), which URP never draws, are left out
  too. Your PC version is not affected.
- **You can see what it is compiling.** While it builds, the status shows which shader it is on and how many
  variants it has, instead of one line for the whole step. When it finishes, the Console lists how many variants
  were compiled and left out, and how long each step took.

## 1.26.2 (2026-11-21)

### Meta / Standalone VR

- **The background Android build is much lighter and quicker.** It compiled shader variants for every feature of
  your own URP settings and every lightmap, fog and instancing combination. In a headset the game always draws
  with its own URP settings, so the build now uses those, and keeps only the lightmap and fog modes your scenes use
  (plus the fog the SDK's Weather and Skybox Cycle turn on) and instancing only where it is used. Far fewer shaders
  to compile.
- **Textures are compressed once instead of twice.** They were imported at full size first and compressed again at
  the headset size; now they are imported straight at the headset size with the fast ASTC compressor.
- **It stays on half your processors.** Unity starts one shader compiler per processor, so the half-the-cores
  setting of 1.26.1 still let it reach about 70%. The background build and every compiler it starts now run on
  the last half of your processors (the efficiency cores on hybrid Intel CPUs), leaving the rest for you.
- The first headset build of a project is still the longest: the background project sets up its packages once,
  and later builds only redo what changed.

### Worlds

- **One credit name that is not a ParelVR account no longer stops the whole world page from saving.** It is left
  out with a warning that names it, and the rest of the credits, the shop theme and the store are saved. Pick the
  person again from the search in Credits: their username can differ from the name they show.

## 1.26.1 (2026-11-21)

### Meta / Standalone VR

- **The background Android build no longer takes your whole CPU.** It runs at below-normal priority on half your
  cores, so the Editor and your other programs stay usable while it works.
- **Headset bundles are built for Vulkan only** (the game runs on Vulkan on Quest). Before, every shader was compiled
  a second time for OpenGL ES, which roughly doubled "Building the Android bundle". The shader check now asks for a
  Vulkan version only.

### Worlds

- **Mirrors in URP worlds now draw for both eyes in VR.**

## 1.26.0 (2026-11-21)

### Meta / Standalone VR

- **The Meta / Standalone VR version is now built on your PC, and your project never switches to Android.** Before,
  the SDK sent what your world or avatar was built from to ParelVR's servers, which were meant to make the headset
  version. Now, right after the PC build, the SDK copies only what the bundle is made of (the scene or avatar and the
  assets it uses, never code) into a small project of its own (`Library/ParelQuestBuild`) and builds the Android
  bundle there with your installed Unity, in the background with no window, while the PC version uploads. Nothing is
  re-imported in your project, the first Quest build imports only that content for Android once, and later builds
  re-import only what changed. When it's done the Android bundle (and, for worlds, the Volt scripts for it) uploads
  with the same publish. Needs Unity's **Android Build Support** module (just the module: the Android SDK, NDK and
  OpenJDK are not needed); without it the Builder says so and offers to publish for PC only.
- **What changes for the headset, on the copy only:** materials whose shaders can't run on a headset (geometry or
  tessellation stages, GrabPass, shader model 4.6 / 5.0, no Vulkan / OpenGL ES version, missing or broken shaders,
  heavy PC shader families) get URP Simple Lit, Unlit or Particles Unlit with their colour, textures, normal map,
  emission, smoothness, culling and transparency carried over. Shaders that run on a headset are kept. Textures,
  sound and meshes are compressed for Android, and lowered step by step until the bundle fits (100 MB for worlds,
  10 MB for avatars). Your own files are never changed.
- **Validation shows what isn't Quest-compatible, as an Android project's Console would.** The world and avatar
  checks now list, under "Meta / Standalone VR": each material that gets a headset shader and why; shaders with no URP
  pass; every pass of the shaders that are kept, compiled for the headset (Vulkan on Android), with the compiler's
  own errors and the pass name; components whose C# scripts don't run in a bundle (write world logic as Volt
  scripts); your project's scripts compiled for Android (errors with file and line); and everything the last Quest
  build reported. Everything Unity prints while building the Android bundle comes back into your Console as
  `[Meta / Standalone VR]` errors and warnings.
- **New menu: ParelVR > Meta - Standalone VR:** Show Last Android Build Log, Clear Android Build Cache, and Check
  Scripts for Android.
- Avatars with protected content by another creator are still built by ParelVR's build server, as before.

## 1.25.0 (2026-11-21)

### Avatars

- **URP avatars upload as they are.** ParelVR runs on URP (since game 0.29.0), but an avatar made in a URP project
  still had every material turned into a Built-in ParelVR material at upload, which the game then had to turn back
  into a URP stand-in: two conversions between render pipelines for every material, losing its look on the way. A URP
  avatar's materials and shaders now go up unchanged, the way URP worlds already do. Only a material that can't draw
  at all (a missing shader, or a shader with errors) is still converted. The avatar checks say so too. Re-upload an
  avatar to get this.

## 1.24.0 (2026-11-19)

### Worlds

- **3D Audio Raycast: sounds that walls muffle, in two components.** **ParelVR/World SDK/3D Audio Raycast Single
  Object** goes next to an AudioSource on one object (a radio, a fire, a speaker). **ParelVR/World SDK/3D Audio Raycast
  Zone** fills an area (a river, a waterfall, rain, a room's hum): outside it the sound comes from the zone's nearest
  point to the player, so a river runs along beside you and a room's hum comes out of its doorway; inside it the sound
  is all around you. The zone is a box, a sphere, or the colliders on it and its children (use triggers; several boxes
  make a long river). Adding the zone makes a child Zone Sound with the AudioSource for your clip (an AudioSource
  already on the object moves onto it). Both play through the headset's 3D audio like players' voices. Rays from the
  player to the sound find the walls, floors and props in between, which muffle it and turn it down: it clears bit by
  bit as you step round a corner, and the object's own colliders never block it. Far sounds lose their highs, and rays
  round the sound measure the room, so closed rooms echo, big ones echo longer and outdoors stays dry. You set what
  blocks it, how much quieter and how muffled it gets behind a wall, how fast it changes, and the echo. The
  AudioSource's own Min/Max Distance still sets how it fades, and World Menu sliders and Volt scripts can still change
  its volume.

## 1.23.0 (2026-11-19)

### Worlds

- **World Portals open when players come near, and show the world through them.** A World Portal now has an
  **Activation Radius** (6 m by default). When a player comes within it, the portal sparks up and spirals open. It
  shows the world's picture and a loading bar while that world loads, then shows the world live through the ring.
  Walking through takes the player straight there with no loading screen, into the world's default instance (one is
  made on the way in if none is open). A card above it shows the world's name, its creator and how many players are
  in it. Walking away spirals it shut. Tick **Always Open** to keep it open all the time. The scene view shows the
  activation radius. Portals with **Show Doorway** off still work as before: walking through joins the world the usual
  way.

### Control panel

- **The SDK stays signed in.** Once you sign in to the control panel, the SDK keeps you signed in on this computer, in
  every Unity project, until you press Sign Out, even after deleting the Library folder. If the server ends the
  session, the SDK signs you back in on its own and carries on with what you were doing (accounts with 2FA only need
  the code). Sign Out forgets the saved sign-in, so nothing signs you back in after that. The SDK's sign-in is its
  own: signing in or out of the game does not change it.

## 1.22.1 (2026-11-18)

### Fixes

- **The SDK compiles again.** 1.21.0, 1.21.1 and 1.22.0 left out a file the Control Panel uses for its Unity version
  notice, so Unity showed `error CS0234: The type or namespace name 'ParelUnityVersion' does not exist` and the SDK
  menus stopped working. The file is back. On those versions the SDK's own updater can't run, so update through
  Unity: **Window > Package Manager > + > Install package from git URL**, enter
  `https://github.com/ParelVR/ParelVR-SDK.git` again.

## 1.22.0 (2026-11-18)

### Worlds

- **Avatar Pedestal: show an avatar in your world and let players wear it.** Add the Avatar Pedestal component
  (**ParelVR/World SDK/Avatar Pedestal**) to the top of your pedestal model and enter an Avatar ID (any avatar, from
  its page on the website or the uploader). When a player comes within the Activation Radius (you set it) a small
  portal ring sparks up on the pedestal, spirals open onto a deep shaft in the portal's colours, and the avatar rises
  up out of it, the full avatar as it looks on the Avatars page in the menu; walking away sends it back down and the
  ring closes. Players press on it to wear it (who may wear it follows the avatar's own visibility). You can also set
  the ring's size, the avatar's height on show, how fast it turns, whether it can be worn, and keep it always open.
  The scene view shows the activation radius, the ring and roughly where the avatar stands. An avatar whose creator
  has blacklisted you won't show on pedestals in your worlds.
- **Auto Port turns other platforms' avatar pedestals into Avatar Pedestals.** Enter a ParelVR Avatar ID on each one;
  the port report lists them.

## 1.21.1 (2026-11-17)

### Updates

- **The update window finishes on its own.** After **Update**, the window could stay on "Updating" until it was
  closed and opened again, even though the new SDK was already installed: it only moved on when Unity reloaded its
  scripts, and Unity skips that reload when the new scripts compile to the same thing. It now watches for the new SDK
  to arrive and for Unity to finish importing and compiling, then shows **SDK updated**. If Unity is in the background
  or Auto Refresh is off, it asks Unity to pick up the new files, and it tells you when Unity reports script errors.
- This fix runs from 1.21.1 on: updating from 1.21.0 to 1.21.1 can still show the old waiting screen once. Close and
  reopen the window (ParelVR SDK > Check for Updates) and it shows 1.21.1.

## 1.21.0 (2026-11-16)

### Your world, your menu

- **World Menu: your world's own menu inside ParelVR's main menu.** Add **ParelVR SDK > World > Create World Menu**
  (or the ParelVR World Menu component), give it a name and an icon, and fill its pages with controls: buttons,
  toggles, sliders, option switchers, page links and text. While players are in your world its icon sits in the main
  menu's top bar and opens your pages in ParelVR's own style. Each player has their own values.
  Without code, toggles switch objects on and off, buttons flip objects, sliders set sounds' volume and option
  switchers show one object per choice. With Volt scripts, `OnWorldMenuButton`, `OnWorldMenuToggle`,
  `OnWorldMenuSlider` and `OnWorldMenuOption` tell you when a player uses a control, and `VoltWorldMenu` reads and sets
  values, names, descriptions, visibility, whether a control can be used, and opens the menu on a page.
  A world has one World Menu: a second one is refused when you add it, and the world check reports any extra (copied
  objects, subrooms) with an Auto Fix. The world check also catches missing ids, duplicate ids and page links to pages
  that don't exist. In the simulator press M to open your menu.

### Everything runs on URP

- **ParelVR runs every world on URP.** PC, PC VR and standalone headsets all use Unity's Universal Render Pipeline.
  URP worlds look exactly as you made them (your own URP asset, renderer features, volumes). Worlds made with the
  Built-in pipeline or HDRP still load, with their materials shown as URP Lit copies (and HDRP lights scaled into
  URP's range); the world check now says so. Switch your project to URP for the best result.

### Auto Port

- **Auto Port replaces other platforms' components instead of switching them off.** Avatar descriptors (view
  position, lip sync, eye look, playable layers, colliders, Expressions), bone physics and their colliders, contacts,
  head chop, spatial audio, stations, constraints (as Unity's own), animator state behaviours (parameter drivers,
  tracking / layer / locomotion control, pose space, play audio), Expressions menus and parameters (new ParelVR assets
  next to the originals), world descriptors and spawn points, pickups, object sync, mirrors, portals and video players
  (with their screens and speakers) become their ParelVR counterparts with the same settings, and the originals are
  removed. What ParelVR has nothing like (Udon scripts, avatar pedestals, upload IDs) is removed too, and listed.
  It works with or without the other platform's SDK in the project: without it the settings are read from the saved
  scene, prefab or asset file. Project prefabs are ported in the prefab itself, so every copy is fixed. Missing scripts
  that belong to your own project are never touched, and nothing runs while the project has compile errors.
  Use **ParelVR SDK > Auto Port**, the scene scan's Auto Fix, or switch on Auto Port Content to run it before every
  build. Undo takes it back. Convert to Motion Bones now goes through it and removes the originals.

### Volt: late joiners and global events

- **Late joiners see everything.** A player who joins an instance gets every synced field, who owns what, held
  pickups, seats, object pools and physics settings even when their world takes a while to load (before, what was sent
  while they were still loading was lost). Video players start at the same point in the video as everyone else's.
- **`VoltNetworkTarget.AllBuffered`**: a network event that runs for everyone now and for every player who joins later,
  once and in order. Global toggles, buttons and anything late joiners must see: `SendNetworkEvent(VoltNetworkTarget.AllBuffered, nameof(Toggle))`.
- **`OnPlayerReady(VoltPlayer player)`**: a player has loaded the world and caught up. Network events sent to them now
  arrive (`OnPlayerJoined` comes while they may still be loading); for the local player it comes once, when this
  client is caught up.
- **Faster global interactions.** A synced field changed by a player who is not the instance master reaches everyone in
  one trip instead of waiting for the master first, scripts that serialize by hand send each change at once (up to 30
  a second), and script messages leave at the end of the frame instead of on the next network tick.
- **Volt Graph:** "Set Active For Everyone" (a global toggle in one node, late joiners included) and an `AllBuffered`
  choice on Send Network Event.
- Fixed: Volt Object Pool was listed as "Volt Object Sync" in the Add Component menu.

## 1.20.0 (2026-11-11)

### Your quality settings go with your world

- **URP and HDRP worlds now carry your project's quality settings.** The quality level you work in decides things your
  pipeline asset doesn't: how far away trees and models switch to their simpler LODs (LOD bias, maximum LOD level),
  how sharp textures stay at an angle (anisotropic filtering), the texture quality limit, whether realtime reflection
  probes update, how baked and realtime shadows mix (shadowmask mode), mesh LOD, texture streaming and the terrain
  overrides. The Builder now uploads them with the world, and the game runs the world on them instead of the
  player's graphics preset, so trees, shadows and textures look the way they did in your editor.
- Re-upload a URP or HDRP world to get this. The upload log lists the quality level and values it took.

## 1.19.1 (2026-11-11)

### Converted materials keep their textures and cut-out

- **Custom shaders keep their textures when converted.** Materials made with Shader Graphs or store shaders (SpeedTree
  and the like) are read by their shader's own main texture, colour, normal map, cut-off and emission properties
  (found by the shader's [MainTexture] / [MainColor] / [Normal] flags and by name), so the converted version is no
  longer white.
- **Leaves stay cut out.** Alpha clipping switched on with URP's / Shader Graph's own toggles is kept, and the render
  queue and tags are read from the sub-shader the material was made for, so cut-out foliage no longer turns solid.
- Vegetation (trees, leaves, grass, bark) is no longer converted as metal.

## 1.19.0 (2026-11-11)

### God rays and ground fog from your own effects

- **Volumetric light / god rays and fog scripts now show in ParelVR.** A world can't bring code with it, so a
  renderer feature or fog script from a store asset used to load as "missing" in the game. The Builder now reads
  their settings when you upload (god rays: intensity, density, distance, scattering, tint; fog: density, height,
  colour, distance) and the game draws matching sun shafts (cut by the sun's shadows) and height fog.
- Worlds lit with Bakery keep their baked lighting in the game (game side; nothing to change in your project).
- Re-upload a URP world to get this.

## 1.18.0 (2026-11-11)

### Your project's pipeline settings come with your world

- **God rays, volumetrics and renderer features show up in ParelVR.** A URP or HDRP world now uploads with your
  project's own pipeline asset (for URP with its renderer and renderer features: SSAO, decals, screen-space shadows,
  full-screen passes, volumetric light) and your project's default volume profile (where HDRP keeps fog, volumetric
  lighting, exposure and sky). ParelVR runs your world on them, so it looks the way it does in your editor.
- Renderer features from your own scripts or a store asset need their code in ParelVR; Unity's own features work.
- Re-upload a URP / HDRP world to get this. Worlds uploaded before still load on ParelVR's own URP / HDRP settings.

## 1.17.0 (2026-11-11)

### Your URP and HDRP worlds, exactly as you made them

- **Nothing is converted any more.** A URP world, or an HDRP world built for PC, is uploaded as it is: ParelVR now
  switches to its own URP or HDRP for your world, so your materials, Shader Graphs, lights, volumes, sky, fog and
  post-processing look the same in the game as in your editor.
- Use **URP / HDRP 17.4.0** on **Unity 6000.4** so your shaders match the game's. The Builder warns you if your
  versions differ.
- HDRP worlds built for Meta / Standalone VR are still converted, since headsets can't run HDRP. Built-in worlds are
  unchanged.

## 1.16.2 (2026-11-11)

### URP fog comes with your world

- **Your fog shows up in ParelVR.** URP worlds that draw their haze with a fog script (terrain ground fog,
  volumetric fog assets) used to arrive with no fog at all, so far-away trees stayed sharp. ParelVR now reads that
  fog when you upload and turns it into ParelVR volumetric fog: the same colour, thickness and reach, lit by the
  fog's own light, fading over the horizon just like in your editor.

Re-upload your world with 1.16.2 to bring its fog along.

## 1.16.1 (2026-11-10)

### HDRP worlds look like they did in HDRP

- **The right sky.** HDRP volume profiles often hold several skies, but only the one your Visual Environment picks
  is drawn. ParelVR now converts exactly that one, so a leftover Gradient Sky no longer replaces your real sky.
- **Sunsets work.** A low sun now turns orange and dims through the atmosphere just like in HDRP's Physically
  Based Sky, and a sun below the horizon stops lighting the world.
- **No more flickering light.** Clouds now hide a low sun completely instead of sweeping bright and dark stripes
  across the ground.
- **Sharper clouds** in the sky on PC, with no blocky edges.
- **Real ocean waves.** Your HDRP ocean's wind now builds proper choppy waves instead of a long, flat swell.
- **Subsurface materials** (skin, wax, leaves) no longer show pink.

Re-upload your world with 1.16.1 to get the right sky. Worlds you already uploaded get the new waves, the
cloud fix and working reflections as soon as players update ParelVR.

## 1.16.0 (2026-11-10)

### Your HDRP world, all of it

- **Real volumetric fog**: light shafts through the sun's shadows, lamps glowing in the fog, avatars fogged too.
- **Physically Based Sky** with ozone, sunsets and the sun disk; **Gradient** and **HDRI** skies with the **Cloud Layer**.
- **Volumetric clouds** that drift with the wind and cast shadows on the ground.
- **HDRP Water**: oceans to the horizon, rivers and pools with waves, ripples, reflections, refraction, foam,
  caustics, an underwater view, deformers and excluders.
- **Screen-space reflections, screen-space GI, contact shadows, micro shadows** and **real-time area lights**.
- **Refraction, clear coat, iridescence, anisotropy**, double-sided normals and specular anti-aliasing on materials.
- **Custom / External tonemapping, channel mixer, colour curves, split toning, shadows-midtones-highlights, Pannini.**

Re-upload your world with 1.16.0 to get all of it.

## 1.15.0 (2026-11-10)

### Volumetric fog that finally looks like your HDRP world

HDRP fog got a big upgrade. Worlds now show the soft, glowing haze you built in HDRP instead of dark smoke:

- **Fog lit by your sky.** HDRP lights its fog with the sky, and that light didn't make it across, so fog only
  caught the sun and turned grey and murky. ParelVR now lights your world and its fog from your sky when it
  loads, so haze is bright and coloured the way you set it.
- **The sky fades into the fog.** Before, the ground disappeared into the fog while the sky stayed perfectly clear,
  leaving a hard line along the horizon. The sky now fades into the fog too, just like in HDRP.
- **Your fog colour, at the right brightness.** HDRP keeps the fog colour in real-world light units. It's now
  converted with your scene's exposure, so it matches what you saw in the editor.

Worlds you already uploaded get the first two fixes as soon as players update ParelVR, no re-upload needed.
Re-upload with 1.15.0 to get the corrected fog colour too.

## 1.14.0 (2026-11-10)

### HDRP worlds come to ParelVR with everything that makes them look incredible

ParelVR Rendering just levelled up. The HDRP features that used to stay behind now come with your world, rebuilt
for ParelVR so they stay fast on PC, in VR and on Meta / Standalone VR:

- **Subsurface scattering.** Skin, wax, marble, leaves: HDRP Subsurface Scattering and Translucent materials now
  use the new **ParelVR Subsurface** shader. Light softens and glows under the surface in your Diffusion Profile's
  colour, and shines through thin parts from behind (thickness map, transmission tint).
- **Every Layered Lit layer.** All 4 layers of HDRP Layered Lit, each with its own colour, normal and mask maps,
  tiling and remaps, blended by your layer mask and vertex colours, on the new **ParelVR Layered Lit** shader.
- **Decals.** HDRP and URP Decal Projectors are baked straight into the surfaces under them when you upload: same
  place, same UVs, same look, and they cost nothing to project while people play (Meta / Standalone VR too).
- **Volumetric fog.** HDRP fog comes over as real ParelVR volumetric fog: thick at the bottom and thinning with
  height, the sun glowing through it, and your **Local Volumetric Fog** boxes (up to 4), in their colours. It's drawn
  right inside the ParelVR shaders: no extra pass, the same in a headset.
- **Post-processing.** Bloom, tonemapping (ACES / Neutral), colour adjustments, white balance, lift / gamma / gain,
  vignette, film grain, ambient occlusion and more are carried over (URP volumes too) and shown by ParelVR's
  post-processing. In a headset, depth of field, motion blur, lens distortion and chromatic aberration are left out
  so nobody gets sick.

Built to stay fast: on a GTX 1060 at 1080p in a heavy test scene, volumetric fog with four fog boxes costs about
3 %. What still has no ParelVR equivalent (screen-space reflections, contact shadows, screen-space GI, refraction) is
listed in the upload report, so you always know.

## 1.13.0 (2026-11-10)

### ParelVR now has its own rendering technology

This is the biggest SDK update yet. **ParelVR Rendering (PVRP)** is now built into the SDK: a rendering framework made
for ParelVR that takes content from any Unity render pipeline, makes it look right in ParelVR, and keeps it fast on
PC and on standalone headsets. You don't have to do anything to use it: it works every time you build.

- **Upload from URP and HDRP projects.** Worlds and avatars made in a Universal or High Definition Render Pipeline
  project now come to ParelVR looking the way you made them. On upload, the SDK turns their materials into ParelVR
  materials that keep their colours, textures, normal maps, metallic and smoothness (HDRP mask maps used as they are),
  emission, transparency and cutouts. HDRP worlds go further: their lights, sky, fog and reflection probes are brought
  over at your scene's own exposure, so a sunlit HDRP scene stays sunlit and its emissive signs keep their glow. All of
  it happens on the build's own copy. **Your scenes, prefabs, materials, textures and lighting are never changed.**
- **No more pink.** A material whose shader is missing, broken or can't run gets a ParelVR material that keeps
  whatever colour and textures it can, instead of rendering magenta. In the SDK at upload, and in ParelVR when your
  content loads. Each fix is logged with the material's name and its original shader.
- **The ParelVR shader library.** ParelVR Lit, Cutout, Transparent, Simple Lit, Unlit, Emissive, Particles (Lit and
  Unlit) and Skybox, built on Unity's Standard lighting so they look like the Standard shader on PC. On Meta /
  Standalone VR the same materials switch to a lighter version of each lit shader on their own: cheaper lighting and
  far fewer shader variants, with nothing to set up.
- **Smarter Meta / Standalone VR versions.** ParelVR's conversion server now gives your world's heavy models distance
  LODs (Unity 6.2+), keeps lights marked Important within the headset's per-pixel light limit, estimates how much
  GPU memory your textures need, and tells you in the conversion summary exactly what's over a headset's budget
  (triangles, draw calls, texture memory, realtime lights).
- **Rendering checks in the Builder.** New **World Rendering** and **Avatar Rendering** checks (Settings > Scan Now
  and the Builder) show what will be converted at upload, anything that can't be shown and why, missing textures, and
  what's over the standalone headset budget. They're advice only and never block an upload.
- **Compatibility reports.** **ParelVR > Rendering > Compatibility Report** checks your whole project, the open scenes
  or selected materials for PC and for Meta / Standalone VR, and writes the details to `Logs/PVRP/`.
- **Nothing changes for content that already works.** A Built-in world or avatar whose materials all render is built
  exactly as before: no copies, no conversion.

What's not carried over from HDRP (subsurface scattering, extra Layered Lit layers, decals, volumetric fog, HDRP
post-processing) is listed per material and per scene in the reports, so nothing disappears without you knowing.

## 1.12.1 (2026-11-10)

- **Publishing survives short connection drops.** Uploads (thumbnail, bundle parts, project) try again for about two
  minutes when the connection or ParelVR's proxy drops (errors like 502, 503 or 530), instead of failing the publish
  after a long build. If only the thumbnail can't be sent, the world still publishes and the Builder says to use
  Save Details to send the picture again.
- **A scene linked to a deleted world publishes as a new world.** Before, the Builder seemed to update the deleted
  world and then failed with "Only the owner can do that". It now makes a new world and saves its Blueprint ID in the
  scene. A world that was transferred to another player says so, instead of a plain "Only the world owner" error.
- **Import World works for transferred worlds and big projects.** ParelVR now keeps the project saved on every publish, so a world's
  owner (including a new owner after a transfer from the website) can bring it into Unity with Import World on any computer.
  Projects over 48 MB upload in parts, so the 100 MB proxy limit no longer stops them.

## 1.12.0 (2026-10-31)

- **Upload for someone else.** In the avatar and world Builders, above the upload button, turn on **Upload for someone
  else** and search for the player by name or username (results show their picture, name and @username). Build &
  Send Upload Request builds it as usual, then sends the build to ParelVR, where it's held privately, and asks the other
  player. They get an email with a **Review** button and approve or deny it on their dashboard. While you wait, the
  Builder shows the request as pending (with its request ID and a Cancel Request button). Denied or cancelled: nothing
  is uploaded and the build is deleted from your computer. Approved: it's uploaded to their account as a new avatar or
  world, and your scene's Blueprint ID stays the same. Avatars that use another creator's protected content can't be
  sent this way. The build, its details and three pictures (the model without textures, its textures, and both
  together) are kept for ParelVR Support, so a player who didn't expect a request can report it with the request ID.

## 1.11.1 (2026-10-31)

- New **Feedback** tab in the Control Panel (also **ParelVR SDK > Help > Send Feedback**). Send a bug report, an idea
  or anything else about the SDK straight to ParelVR Support as a ticket, with up to three pictures (a PNG / JPG file
  or a snap of the Scene view). The reply comes to your email. It works signed out too; signed in, the ticket is linked
  to your account. SDK and system details are added only while that option is on, and the tab shows exactly what they are.
- **Check for Updates** now also finds a newer SDK with the same version number when it was copied in by hand or
  downloaded before (it compares the newest changelog notes). Those installs used to stay on "up to date".
- Fixed the SDK not compiling on Unity 6.0 to 6.3 (`CS1503: cannot convert from 'UnityEngine.FindObjectsInactive' to
  'UnityEngine.FindObjectsSortMode'` in four avatar editor scripts). They used a call that only exists in Unity 6.4.
- Fixed the avatar's head spinning in full circles in avatar test play mode when you looked up or down on desktop.
  This happened on avatars with no Base layer, or with a Base layer that never moves the neck or head.

## 1.11.0 (2026-10-28)

### Player Parameters

- **ParelVR SDK > Volt > Player Parameters** (also a page of Volt Settings): named values every player carries in your
  world, laid out like the Animator's Parameters list. Add Bool, Int or Float rows with **+**, set each one's default,
  and tick **Saved** (kept on the player's account and restored on their next visit to the world) and **Synced** (sent
  to everyone in the instance). Synced values share 256 bits: Bool 1 bit, Int and Float 8 bits. Right-click a row to
  change its type, duplicate or delete it; the search field filters the list.
- **Create Player Parameters** makes the asset, points the World Descriptor at it and installs the `PlayerParameters`
  world script, which reads and writes them from any of your scripts:
  `PlayerParameters.GetBool(player, "IsVIP")`, `PlayerParameters.SetInt("Team", 2)` for the local player,
  `PlayerParameters.SetFor(player, "Team", 1)` from the instance master, and
  `PlayerParameters.AddListener(this, nameof(OnChanged))` to hear about changes (`ChangedPlayer` / `ChangedName`).
- Each player's own client sets their values, clamps them and sends only changes (at most ten times a second);
  defaults are never sent, since every client starts from the same list. Players who join later get everyone's current
  values. A schema hash keeps clients with a different list from applying each other's values. The world needs the
  Networking and Storage capabilities, which are turned on for you.
- This first version runs as a world script. A built-in `VoltPlayer` API for player parameters comes in a later SDK and
  game update.

### Fixes

- **World Play Mode always spawns you.** A world without Volt scripts, a world whose scripts failed to load, and Enter
  Play Mode settings without a scene reload all used to leave Play Mode with no player at all. The stand-in player now
  spawns at the spawn point in every case, and the scripts are prepared even when the scene is not reloaded.
- **Sign-in no longer goes stale.** The SDK now checks your saved session with ParelVR when Unity starts, when you come
  back to the control panel (at most every two minutes) and before every Build & Publish. When ParelVR no longer
  accepts it (it expired, or you signed out elsewhere), the control panel tells you and asks you to sign in again,
  instead of showing an empty Content Manager or failing an upload with an authentication error half way through.
- The saved API environment is read before the first request, so requests no longer go to the wrong server right
  after Unity starts; a session is kept per environment, and changing the environment signs you out of the server that
  issued your session.

## 1.10.0 (2026-10-27)

### Protected avatars

- **ParelVR SDK > Protected Content > Make Sellable File** (for an avatar you protected on the ParelVR website) makes
  the file you sell. It only holds stand-ins: blocky models, 32 px textures and silent sounds with the real bones,
  weights, blendshapes and material slots, so buyers can set the avatar up and customize it, but there's nothing worth
  exporting from their project. Your real files go to ParelVR, sealed with the avatar's own key.
- **Import Protected File** (also under Assets) checks the file with ParelVR and imports the stand-ins. Buyers you
  haven't approved go on your Pending list.
- Publishing an avatar that uses stand-ins never uploads what was built locally: the avatar is sent to ParelVR's build
  server, which swaps the stand-ins for your real files and builds it (and its Meta / Standalone VR version). Only
  whitelisted buyers, and you, can publish it.

## 1.9.0 (2026-10-25)

### Subrooms (Volt API 1.5)

- Every enabled scene in File > Build Profiles uploads with the world, in its one bundle. Players arrive in
  **MainScene**; `VoltScene.Switch("SceneName")` moves the local player into another scene of the world, with no
  download and in the same instance. Players in other subrooms are not shown or heard, and scripts network only with
  players in the same subroom. Give each subroom its own ParelVR Spawn Point.
- Building stops with an error when no scene is called MainScene ("You need a "MainScene". Fix this by renaming 1 of
  your scenes to MainScene."), when the open scene isn't in Build Profiles, when MainScene isn't the open scene, and
  when a script calls `VoltScene.Switch("X")` for a scene that isn't in Build Profiles ("You're calling "X", but "X"
  isn't in Build Profiles.").
- `VoltScene.Switch` works in Play Mode: the scene playing is swapped for the subroom and its scripts start.
- `VoltWorld.Players` / `PlayerCount` are the players in your subroom; `VoltInstance.PlayerCount` counts every subroom.

### Worlds

- New **ParelVR Weather** component: Clear, Rain, Snow, Fog or Storm (rain with lightning and thunder). Rain and
  snow fall in a box around the player's own view, so they cost the same in any size of world.
- New **ParelVR Skybox Cycle** component: several skyboxes in one world, each with its own ambient light, fog and
  sun. Switch by hand (Next / Previous / SetSky, from a button or Volt) or let the world cycle through them.
- **Save Details (no rebuild)** in the Worlds panel saves the name, description, tags, thumbnail, credits and store
  without building and uploading the world again.

### Video players

- Live streams (YouTube live, Twitch, Kick) play in Play Mode on Windows, with picture and sound in sync, and can be
  paused and rewound like in the game.
- YouTube links are allowed as youtube.com / youtu.be instead of each exact host, and a video player no longer
  needs a web domain of its own just to play.
- ParelVR Video Player warns when it is given a video page address (YouTube, Twitch, Kick), which Unity's player
  cannot open; use the Volt video player for those.

### Avatars

- **Convert to Motion Bones** (Avatar Tools): turns another platform's bone physics and their colliders into
  Motion Bones. That platform's SDK must still be in the project while you convert.
- Eye rotation fields keep the angles you type (no more -10 turning into 350 while editing), and with Linked eyes
  the other eye shows the same rotation while one is turned.
- The validator no longer flags hair chains as the jaw when Unity's rig maps the Jaw to a child of the head.
- The avatar build section folds away, so the docked panel's footer can be kept small.

### Standalone (Quest)

- Shaders the conversion server rewrites for mobile are accepted by the Quest checks.

### Editor

- The update window can be resized, and long release notes scroll instead of being cut off.
- In Play Mode, the click that focuses a text field no longer types into it.

## 1.8.5 (2026-10-24)

### Uploads

- Worlds and avatars over 48 MB now upload in 32 MB parts, so big bundles no longer fail at the 100 MB proxy limit.
  The server joins the parts and checks them before saving.

## 1.8.4 (2026-10-24)

### Motion Bones

- Fixed bones folding over when moving fast below 90 fps (for example 60 fps in the Editor). The chain's root was eased
  across the frame's substeps while the bones hanging off it were moved all at once, throwing them ahead of their
  rest by a share of every frame's movement.
- Even with Limit Type None, a bone can no longer swing more than 120° from its rest direction.
- A collider push can no longer shove a bone past its Limit.

## 1.8.3 (2026-10-23)

### Motion Bones

- Grabbing and pulling a bone hard no longer bends it past its Limit (Angle, Hinge or Polar), so it can't be folded
  over by hand any more.
- New **Jiggle** preset: loose and bouncy (Pull 0.15, Spring 0.5, no Gravity) inside a 35° Angle limit. For jiggly
  parts, keep a Limit on: with Limit Type None nothing stops a hard pull or a sudden stop from folding the bone.

## 1.8.2 (2026-10-23)

### Motion Bones

- Loose, jiggly setups (low Pull, no Gravity or Stiffness) now move with the body instead of staying put and folding
  over when the avatar moves: bones are only slowed against their own swing, not against the avatar moving through
  the world, so steady movement carries them along and starting, stopping and turning make them bounce.
- Spring (Momentum in Advanced) now behaves like the slider says: around 0.3-0.5 bones overshoot and bounce once or
  twice before settling, higher values keep bouncing longer, 0 settles without overshoot. Before, anything below
  about 0.7 never bounced. Existing Motion Bones will feel a little livelier; lower Spring if one is too bouncy.

## 1.8.1 (2026-10-23)

### Portals in worlds

- **Local Portal In / Local Portal Out**: walking through a Local Portal In takes the player to its Local Portal Out in
  the same world, keeping where they stand in the doorway and the way they walk. Both draw a doorway outline, a ring
  at the foot and a facing line in the Scene view, like the Spawn Point. Several Ins may share one Out; "Two Way"
  lets an In be walked into from either side.
- **World Portal**: enter a World ID; walking through takes the player to that world. "Show Doorway" draws the
  ParelVR portal on all three (off: use your own models).

### Motion Bones

- Walking, flying and smooth turning no longer leave bones trailing far behind (moving left left them stuck out to
  the right): the avatar's own movement is mostly carried through, so only starting, stopping and sharp moves swing
  them, the way creators expect.

## 1.8.0 (2026-10-21)

### Platforms: build once, ParelVR makes the standalone version

- The world and avatar Builders have a Platforms section: PC / PCVR and Meta / Standalone VR. You build on PC only;
  with Meta / Standalone VR on, each publish also sends ParelVR what the PC bundle was built from (the scene or avatar
  and the assets it uses, never scripts), and ParelVR's servers make the standalone build from it: shaders moved to
  mobile ones, textures compressed and sized for a headset, sound compressed, realtime shadows, realtime probes and
  post-processing turned off, particles capped, and on avatars no lights, cloth or cameras. It usually takes a few
  minutes; the Builder and the Content Manager show where it is (queued, converting, ready or why it failed).
- Removed: the platform dropdown on the world Builder (which switched the project to Android) and "Also publish an
  Android (Quest) build" on the avatar Builder. The Quest Compatibility checks and their auto-fixes are gone too; they
  changed your PC materials, and the server now does that work on its own copy.
- A project still set to Android is offered the switch back to Windows when you publish a world.
- Turning a platform off stops offering the world or avatar there; turning it back on brings the last build back
  until the next one is ready.
- New mobile shaders in Runtime/Shaders/Mobile: ParelVR/Mobile/Toon Lit, Standard Lite, Unlit and Particles.

## 1.7.0 (2026-10-21)

Volt API 1.4. Worlds built with this SDK need the ParelVR client update that brings API 1.4.

### Multi-client play mode

- ParelVR SDK > Volt > Multi-Client Play Mode: every window of the project in play mode is another player of the same
  instance, each with its own Game view, its own copy of the world and its own network session, so synced fields,
  ownership, network events and master hand-over can be tested in the editor. Add players with Unity's Multiplayer
  Play Mode (ParelVR SDK > Volt > Add Players); a second editor on the same project works too.
- Other players show as the loading avatar with their nameplate, posed from their head and hands, and world triggers,
  raycasts and OverlapSpherePlayers find them as players.
- Volt Settings: port, an added delay for every message and a share of unreliable messages to drop, to see how scripts
  cope with a poor connection. The top of the Game view shows who you are, who is master and how many are in.

### Render textures (Volt API 1.4)

- VoltRenderTexture.Create(width, height) makes a render texture (16 to 2048 px a side, 16 per world, 16 million
  pixels in all), freed with the world or with Release(); Clear(color) fills it. Render textures that are part of the
  world can be assigned in the inspector as VoltTexture / VoltRenderTexture fields.
- VoltCamera.TargetTexture sets what a world camera draws into; VoltCamera.Render() draws one picture on request.
- VoltRenderer.SetTexture(property, texture) and SetTexture(texture) put a texture on one renderer (screens, monitors,
  portals); GetTexture reads it. VoltImage.Texture shows one on a raw image.

### Avatar simulator

- ParelVR SDK > Avatar Simulator > Test Avatar in Home Hub (or Test in Simulator on the Builder tab): play mode puts
  you in the ParelVR Home Hub, fetched from the backend with its scripts, wearing the selected avatar. The world is
  cached and only downloaded again when the backend has a newer build. Without a connection: a plain floor.
- The avatar runs as in ParelVR: Base layer, Additive, Gesture, Action, FX and Sitting layers, Expression Parameters
  (saved ones are remembered), built-in parameters (velocity, grounded, seated, gestures, VR mode ...), Parameter
  Driver, Locomotion Control and layer controls, Motion Bones and contacts.
- R opens the radial menu with the avatar's Expressions Menu: toggles, buttons, sub menus and the radial, two-axis and
  four-axis puppets. Left / Right Shift + F1-F8 set hand gestures. In VR the left menu button opens it.
- V switches to third person; your head shows in mirrors and third person and hides in your own view.
- T brings out a test hand: someone else's hand that follows the mouse, touches your receivers, bumps Motion Bones and
  grabs them while the mouse button is held.
- Humanoid avatars without a Base layer get a simple idle and walk instead of their import pose.
- World scripts can read the avatar's parameters and fingers (VoltPlayer avatar members).

### Contacts

- Box shape, besides sphere and capsule.
- One receiver, many parameters: besides its main parameter, a receiver can set Touching, Entered, Exited, Proximity,
  Count (how many touch it), Taps (a counter that goes up every touch), Speed, Direction X / Y / Z (where it was
  touched from) and From Self / From Others. A headpat or a boop is one component.
- Pulses are held (Hold, default 0.1 s) so animators and other players never miss them; Smoothing glides proximity,
  speed and direction; Min touch speed applies to taps too; Value sets what Constant and On Enter write.
- Haptics: the controller of the wearer's hand that touches a receiver vibrates.
- Active When: a contact exists only while an avatar parameter is on, instead of animating the component.
- From: react to other avatars, the world's own senders, or both. Box receivers can measure proximity from the front.
- In worlds, a receiver calls On Contact Enter / On Contact Exit, wired to a Volt script's method like a UI button.
- The inspector: presets (Headpat, Boop, Hug, High Five, Stomp, Hand Touch) that place the receiver on the right
  bone, body-part buttons instead of typing tags, "+ Also set" for outputs, a button that adds the parameters to the FX
  controller, a radius handle in the Scene view and live values in play mode.
- Validation: parameters no playable layer has, tags past 16, receivers nothing can touch, events on avatars (ignored).
  Local Only contacts no longer count toward the performance rank.

## 1.6.0 (2026-10-21)

Volt API 1.3. Worlds built with this SDK need the ParelVR client update that brings API 1.3.

### Mirrors

- ParelVR Mirror (GameObject > ParelVR > Mirror, or add the component to a quad): a mirror that renders itself, one
  picture per eye in VR, in ParelVR and in play mode alike. Layers, resolution, anti-aliasing, distance and tint are
  set on the component.
- Custom mirrors: give the component your own material. Its shader receives the reflection as _ReflectionTexLeft and
  _ReflectionTexRight (see the SDK Mirror shader for how to sample them), so frames, tints and effects are yours.
  Mirror scripts of your own do not run in uploaded worlds; this is the way to make one.

### Nameplate badges

- VoltPlayer.SetBadge(object) keeps a world object above that player's nameplate, facing the viewer;
  VoltPlayer.ClearBadge and VoltPlayer.NameplatePosition go with it.

### Play mode

- You have a body: ParelVR's loading avatar stands in for yours (body, head, hands that follow the view or the
  controllers) with your nameplate above it and its loading bar, so mirrors and badges can be tried.
- World UI works: the crosshair (or a VR hand) hovers, clicks, drags sliders and scrolls on world-space canvases. The
  scene's own input modules are switched off while it runs, so nothing clicks twice.
- Typing: selecting a text field (legacy or TextMeshPro) opens an on-screen keyboard in front of you, usable in VR
  and with the crosshair; the physical keyboard types too, and walking keys do not move you while you type. Esc stops
  typing.
- Video players work: YouTube links play as in ParelVR, a scene with a Volt Video Player turns the Video capability on
  and allows the domain of its start address, and a scene with Volt components but no scripts (video players,
  pickups, seats) now gets the world runtime it needs, in play mode and in the uploaded world.

## 1.5.2 (2026-10-21)

- Remove SDK removes all of it. It also takes the SDK out of Packages/manifest.json, so Package Manager no longer
  downloads it again when it was installed from Git and then updated. Files Unity still has open (its DLLs) no
  longer stop the rest from being deleted, and are deleted as soon as Unity closes. It also clears the updater's
  ProjectSettings/ParelSdkInstall.json and Temp/ParelSdkUpdate.

## 1.5.1 (2026-10-21)

- Play mode takes the mouse when the simulator starts, so you look around by moving it. Esc frees the mouse; a click
  on the Game view takes it again.
- Play mode puts you at the world's ParelVR Spawn Point (the enabled one with the highest priority, facing as set),
  as the client does, instead of only at an object named Spawn.

## 1.5.0 (2026-10-21)

Volt API 1.2. Worlds built with this SDK need the ParelVR client update that brings API 1.2; older clients refuse them
(VLT1003).

### New in VoltCS

- VoltRandom: random numbers that are the same on every client for a seed and an index, plus VoltRandom.Hash.
- VoltEvents.Broadcast: calls a method by name on every script of the world.
- VoltRuntime.Language: the player's two-letter language code.
- VoltPlayer: GetTag/SetTag, GetFingerCurl, GetGesture, GetAvatarParameter, SetAvatarParameter, SetVoiceGain,
  SetVoiceDistance and ResetVoice.
- OnHoverEnter and OnHoverExit events for objects the player points at.
- VoltDialogs: notifications and yes/no questions on the player's HUD, answered through OnDialogResult.
- VoltObjectPool: scene objects the master spawns and returns for everyone, late joiners included.
- VoltNetworking.InterestDistance: synced objects and scripts far from every other player send less often.
- VoltInstance.Kick, Ban, Unban, IsBanned and BannedNames (master only).
- VoltLeaderboard and VoltAchievements, kept in world and player storage.

### Editor

- Hot reload: saving a script in play mode compiles it and swaps it into the running world, keeping field values
  (Volt Settings, on by default; ParelVR SDK > Volt > Hot Reload, Ctrl+Alt+R).
- Volt Graph: a node editor for world scripts (Create > ParelVR > Volt Graph); Generate writes a VoltCS script.
- Network Cost window: bytes per update and per second for every script's synced fields.
- Test in VR (ParelVR SDK > Volt > Test in VR): play mode uses a headset through XR Plug-in Management. Grip grabs,
  trigger uses, left stick moves, right stick turns.
- The ParelVR SDK panel is an ordinary window now and docks next to the Scene and Game views.

### Fixes

- Play mode: objects no longer vanish and reappear as you look around. The simulator camera ignored a stale occlusion
  bake the way the client already does.
- Play mode: pickups and interactables can be clicked through trigger zones; the mouse wheel pushes and pulls a held
  object.
- Play mode no longer stalls on big scenes while the scene is prepared, a compiler that hangs is stopped after two
  minutes, and a simulator that fails to start leaves the world running without scripts instead of taking the editor
  down.

## 1.4.0 (2026-10-20)

### Quest worlds

- Selected Platform in the Build bar is now a dropdown: pick Windows or Android to switch the project's build
  target from the SDK window. If that platform's build support isn't installed, it says how to add it in Unity Hub.
- While Android is the build target, the world validations include a Quest Compatibility check. Missing shaders,
  shaders with compile errors, geometry shaders, tessellation and Android Graphics APIs without Vulkan and
  OpenGLES3 have to be fixed before building.
- It also warns about GrabPass shaders, texture compression other than ASTC, textures over 2048px, point and spot
  lights with realtime shadows, Realtime reflection probes and missing scripts.
- Every Quest issue has an Auto Fix, and Auto Fix All applies them all at once. Shader fixes switch materials to
  mobile shaders, which also changes how they look on Windows; texture fixes cap the size for
  Android only.
- Warnings are now listed under Validations without stopping the build.

## 1.3.0 (2026-10-20)

### World Roles and Permissions

- **ParelVR SDK > World Roles and Permissions**: add co-owners and moderators to your uploaded worlds and choose what each role can do from the world's Settings page on the ParelVR website (edit world settings, ban players, ban groups from hosting, shut down instances, send announcements).
- Owners, co-owners and moderators are protected from instance-master kicks, mutes and warnings.

## 1.2.0 (2026-10-19)

### Check for Updates

- Settings > SDK Updates and ParelVR SDK > Check for Updates open a new updates pane. It checks GitHub
  for a newer SDK, shows the installed and new versions with what changed, and installs it on request:
  through the Package Manager for a Git install, or by downloading it (no Git needed) for any other install.
  When everything is current it says so.

### Building and publishing

- Fixed "An abnormal situation has occurred: the PlayerLoop internal function has been called recursively"
  when building a world or an avatar (Build & Publish, Build & Test, Quest builds): bundles are now built from
  the editor's update instead of an await continuation.
- Textures a world or avatar uses have Mip Streaming turned off at build time, so uploads no longer load
  blurry (Settings > Preferences can switch this off).
- Poiyomi shader locking before an avatar build can be switched off in Settings > Preferences.

### Install

- The SDK can be installed without Git: Package Manager > + > Install package from tarball, using the
  `.tgz` from the releases. Installing from the Git URL needs Git; the README says what to do when Unity
  reports "No 'git' executable was found".

### Motion Bones

- Smoother at any frame rate: frames at 90 Hz or faster now take one step of their own length (at
  120 / 144 Hz no frame is skipped, so chains no longer stutter), slower frames are split into up to four
  steps, and the chain root eases to its new position across those steps. Momentum keeps the same decay
  per second at every step length, so existing settings behave as before at 90 Hz.
- Snap turns carry the chain round with the avatar instead of whipping it. The teleport distance that
  resets a chain now grows with the avatar's scale.
- Robustness: a destroyed bone (outfit toggles, avatar edits) makes the chain re-read its hierarchy
  instead of throwing; a NaN setting or degenerate collider resets the chain to its animated pose instead
  of corrupting the transforms; an error in one Motion Bone no longer stops the others (it is logged,
  rebuilt, and stopped after three failures in a row).
- Hand / finger colliders registered as global keep that status when disabled and re-enabled.
- Performance: colliders are filtered (active, valid, permission, nearby) once per Motion Bone per frame
  instead of per bone per step; owner lookups are cached. Motion Bones over the
  `ParelMotionBoneSystem.MaxSimulatedParticles` budget now rest in their original pose and restart cleanly
  instead of freezing mid-motion, and smaller chains later in the list still fit in the remaining budget.
- New, optional: `ParelMotionBoneSystem.CullDistance` / `Viewer` pause far-away Motion Bones (off by
  default); `ParelMotionBone.ResetSimulation()` for scripts that teleport an avatar; `ExternalForce` (in
  Gravity units, not saved, not networked) as a hook for wind or interactions; `IsSuspended` and
  per-frame counters on `ParelMotionBoneSystem` for debugging.
- Presets: the Motion Bone inspector has **Apply Preset...** (Hair, Long Hair, Tail, Ears, Clothing,
  Accessory, Soft Body), also available as `ParelMotionBone.ApplyPreset`. A preset fills Forces, Limits and
  Stretch & Squish and clears their curves; it never touches transforms, radius, colliders, permissions or
  the parameter. Select several Motion Bones to apply one preset to all of them.
- Different behaviour per state (idle, walking, running, falling): animate the Motion Bone's force
  settings from the avatar's own Animator Controller. They are read every frame, so Animator transitions
  blend between settings smoothly.
- Set-up checks, in the inspector and the avatar Builder: Root Transform outside the avatar, chains that
  move humanoid bones (which fight animation and IK), two Motion Bones moving the same bones, empty
  Collider slots, and colliders without a radius. Tooltips on every setting, and a Runtime section in
  Play Mode (state, bone count, totals, Reset Simulation, Clear Pose).
- Migration: none. No serialized field was renamed or removed, so existing Motion Bones load unchanged.
  Above 90 Hz the simulation now runs once per frame, so it costs a little more CPU than before.
- Still missing: self-collision, collision layers / groups beyond Allow Collision, and shared profile
  assets linked across chains.

## 1.1.0

- `VoltPlayer.Fps`: frames per second a player's client is drawing, as an int.
- `VoltPlayer.Ping`: a player's round trip time to the instance server in milliseconds, as an int.
- API 1.1, bytecode 1.0. Worlds built with this SDK need a ParelVR client that provides API 1.1.

## 1.0.0

- The SDK is one package, `com.parelvrsdk.pvr`: the Creator SDK, the avatar and world components and Volt.
- Volt world scripting: the VoltCS compiler, the Volt virtual machine, the ParelVR scripting API, the editor
  simulator and the tools under **ParelVR > Volt**.
- API 1.0, bytecode 1.0.
