---
title: Gameplay framework for Unity
_disableToc: true
_disableContribution: true
_disableAffix: true
---

<div class="ceres-home">
  <header class="home-intro">
    <h1>Write it in C#.<br>Wire it in a graph.</h1>
    <div class="home-intro-side">
      <p>Ceres is a gameplay framework for Unity. Your C# methods and events become nodes that you connect, debug and hot reload. It also brings Actors, data tables, content builds and a settings UI.</p>
      <div class="home-actions">
        <a class="home-button home-button-primary" href="docs/getting_started.md">Install Ceres</a>
        <a class="home-button" href="docs/flow_startup.md">Build your first graph</a>
      </div>
    </div>
  </header>
  <figure class="demo">
    <div class="demo-canvas">
      <div class="demo-code" aria-hidden="true">
        <div class="code-line"><b class="k">public class</b> <b class="t">Door</b> : <b class="t">FlowGraphObject</b></div>
        <div class="code-line">{</div>
        <div class="code-method" data-m="event">
          <div class="code-line">    [<b class="a">ImplementableEvent</b>]</div>
          <div class="code-line">    <b class="k">public void</b> OnInteract(<b class="k">string</b> user) { }</div>
        </div>
        <div class="code-line">&nbsp;</div>
        <div class="code-method" data-m="open">
          <div class="code-line">    [<b class="a">ExecutableFunction</b>]</div>
          <div class="code-line">    <b class="k">public void</b> Open(<b class="k">float</b> speed)</div>
          <div class="code-line">    {</div>
          <div class="code-line">        <i>// Your C# code</i></div>
          <div class="code-line">    }</div>
        </div>
        <div class="code-line">}</div>
      </div>
      <div class="demo-graph" aria-hidden="true">
        <div class="node node-event" data-m="event"><div class="node-title">Event OnInteract</div><div class="node-row"><span></span><span><i class="port"></i></span></div><div class="node-row"><span></span><span>User <i class="port port-data"></i></span></div></div>
        <div class="node node-function" data-m="open"><div class="node-title">Open</div><div class="node-row"><span><i class="port"></i></span><span><i class="port"></i></span></div><div class="node-row"><span><i class="port port-value"></i> Speed <em>2</em></span><span></span></div></div>
        <div class="node node-log"><div class="node-title">Log String</div><div class="node-row"><span><i class="port"></i></span><span><i class="port"></i></span></div><div class="node-row"><span><i class="port port-data"></i> In String</span><span></span></div></div>
      </div>
      <svg class="demo-wires" viewBox="0 0 1136 340" width="1136" height="340" aria-hidden="true">
        <path class="wire wire-code" data-m="event" pathLength="1" d="M410 124H430L450 65H470"/>
        <path class="wire wire-code" data-m="open" pathLength="1" d="M410 196H700"/>
        <path class="wire" pathLength="1" d="M640 103H658L682 234H700"/>
        <path class="wire wire-data" pathLength="1" d="M640 129H884L914 211H930"/>
        <path class="wire" pathLength="1" d="M870 234H888L912 185H930"/>
        <circle class="code-port" cx="410" cy="124" r="5"/><circle class="code-port" cx="410" cy="196" r="5"/>
      </svg>
    </div>
    <figcaption>Each marked method becomes a node.</figcaption>
  </figure>
  <section class="home-index">
    <h2>Find what you need</h2>
    <div class="index-grid">
      <section class="index-group">
        <h3>Flow</h3>
        <ul class="wire-list">
          <li><a href="docs/flow_startup.md">Quick Start</a></li>
          <li><a href="docs/flow_executable_event.md">Executable Events</a></li>
          <li><a href="docs/flow_executable_function.md">Executable Functions</a></li>
          <li><a href="docs/flow_builtin_nodes.md">Built-in Nodes</a></li>
          <li><a href="docs/flow_custom_node.md">Custom Nodes</a></li>
          <li><a href="docs/flow_codegen.md">Code Generation</a></li>
        </ul>
      </section>
      <section class="index-group">
        <h3>Gameplay</h3>
        <ul class="wire-list">
          <li><a href="docs/gameplay_world.md">World and Actors</a></li>
          <li><a href="docs/gameplay_level.md">Levels</a></li>
          <li><a href="docs/gameplay_animation.md">Animation</a></li>
          <li><a href="docs/gameplay_audio_fx.md">Audio and Effects</a></li>
          <li><a href="docs/gameplay_graphics.md">Graphics</a></li>
          <li><a href="docs/gameplay_ai.md">AI Spatial Queries</a></li>
          <li><a href="docs/gameplay_mod.md">Mods</a></li>
        </ul>
      </section>
      <section class="index-group">
        <h3>Data</h3>
        <ul class="wire-list">
          <li><a href="docs/core_data_driven.md">Data Tables</a></li>
          <li><a href="docs/core_configs.md">Configs</a></li>
          <li><a href="docs/core_localization.md">Localization</a></li>
          <li><a href="docs/core_serialization.md">Serialization</a></li>
        </ul>
      </section>
      <section class="index-group">
        <h3>Content</h3>
        <ul class="wire-list">
          <li><a href="docs/core_resource.md">Resource Loading</a></li>
          <li><a href="docs/resource_export.md">Exporting Groups</a></li>
          <li><a href="docs/core_content_pipeline.md">Content Pipeline</a></li>
          <li><a href="docs/animation_packing.md">Animation Packing</a></li>
        </ul>
      </section>
      <section class="index-group">
        <h3>Runtime Services</h3>
        <ul class="wire-list">
          <li><a href="docs/core_events.md">Events</a></li>
          <li><a href="docs/core_schedulers.md">Schedulers</a></li>
          <li><a href="docs/core_tasks.md">Tasks</a></li>
          <li><a href="docs/core_pool.md">Pool</a></li>
          <li><a href="docs/core_reactive.md">Reactive Integration</a></li>
          <li><a href="docs/core_modules.md">Modules</a></li>
        </ul>
      </section>
      <section class="index-group">
        <h3>UI</h3>
        <ul class="wire-list">
          <li><a href="docs/ui_toolkit.md">UI Toolkit</a></li>
          <li><a href="docs/ui_toolkit_preview.md">UI Toolkit Preview</a></li>
          <li><a href="docs/gameplay_settings.md">Settings</a></li>
          <li><a href="docs/settings_window.md">Settings Window</a></li>
        </ul>
      </section>
    </div>
  </section>
  <section class="home-editor">
    <div class="home-editor-copy">
      <h2>Work on the graph while the game runs</h2>
      <ul>
        <li><a href="docs/flow_debugging.md#breakpoints">Set breakpoints</a> and read port values in Play Mode.</li>
        <li><a href="docs/flow_debugging.md#hot-reload">Hot reload</a> a graph when you save it.</li>
        <li><a href="docs/flow_codegen.md#generated-c-runtime">Generate C#</a> from a finished graph for IL2CPP builds.</li>
      </ul>
    </div>
    <img src="resources/images/ceres_flow.png" alt="A Flow graph in the Ceres editor" loading="lazy" />
  </section>
  <section class="home-install">
    <h2>Install</h2>
    <ol>
      <li><h3>R3</h3><p>Add NuGetForUnity in Package Manager, then install R3 1.3.0 from the NuGet window.</p><div class="copy-line" data-command><code>https://github.com/GlitchEnzo/NuGetForUnity.git?path=/src/NuGetForUnity</code><button type="button" data-copy aria-label="Copy NuGetForUnity URL"><svg class="copy-icon" viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect width="14" height="14" x="8" y="8" rx="2"/><path d="M4 16c-1.1 0-2-.9-2-2V4c0-1.1.9-2 2-2h10c1.1 0 2 .9 2 2"/></svg><svg class="copy-done" viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M20 6 9 17l-5-5"/></svg></button></div></li>
      <li><h3>UniTask</h3><p>Add it from its Git URL.</p><div class="copy-line" data-command><code>https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#2.5.3</code><button type="button" data-copy aria-label="Copy UniTask URL"><svg class="copy-icon" viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect width="14" height="14" x="8" y="8" rx="2"/><path d="M4 16c-1.1 0-2-.9-2-2V4c0-1.1.9-2 2-2h10c1.1 0 2 .9 2 2"/></svg><svg class="copy-done" viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M20 6 9 17l-5-5"/></svg></button></div></li>
      <li><h3>Ceres</h3><p>Add it last. It needs Unity 2022.3 or later.</p><div class="copy-line" data-command><code>https://github.com/AkiKurisu/Ceres.git?path=Packages/com.kurisu.ceres</code><button type="button" data-copy aria-label="Copy Ceres URL"><svg class="copy-icon" viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect width="14" height="14" x="8" y="8" rx="2"/><path d="M4 16c-1.1 0-2-.9-2-2V4c0-1.1.9-2 2-2h10c1.1 0 2 .9 2 2"/></svg><svg class="copy-done" viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M20 6 9 17l-5-5"/></svg></button></div></li>
    </ol>
    <p><a href="docs/getting_started.md">Installation</a> covers fixed versions and assembly references.</p>
  </section>
</div>
