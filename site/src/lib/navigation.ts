export interface PageRef {
  slug: string;
  title: string;
}

export interface NavigationItem extends PageRef {
  description: string;
}

export interface NavigationGroup {
  label: string;
  items: NavigationItem[];
}

/** The order of the pages, shared by every version. Titles come from the pages. */
const DECLARED: readonly { label: string; pages: Readonly<Record<string, string>> }[] = [
  {
    label: "Start",
    pages: {
      "getting-started": "Requirements, building, referencing the modules, and a first window.",
      modules: "What each module may depend on, and the units and axes that all of them share.",
      hosting: "The life of a game: its window, its loading, its time, and its end.",
      testing: "Running a whole game in a test, without a window, and with a clock that the test controls."
    }
  },
  {
    label: "Foundations",
    pages: {
      core: "Fixed-step clock, easing, linear colors, signals, and rays.",
      platform: "The window, its events, the output of the sound, and the thread that owns them.",
      input: "Keyboard, mouse, and controller, and the actions that players can bind to them.",
      assets: "Models, animations, fonts, images, sounds, and music, and what the loaders refuse."
    }
  },
  {
    label: "Scene",
    pages: {
      engine: "Components, the cameras, and extracting a frame from a World.",
      graphics: "The device, the renderer, frames, lights, billboards, and capture to PNG.",
      animation: "Skeletons, clips, fading from one to the next, and the frames of an image.",
      particles: "Effects described by data, and the emitters that move their particles."
    }
  },
  {
    label: "Interface",
    pages: {
      ui: "Text, pictures, text fields, and buttons.",
      screens: "Composing the interface, its layout, its look, and how it follows the game."
    }
  },
  {
    label: "Sound and network",
    pages: {
      audio: "Playing sounds and music, their volumes and positions, and how many fit at once.",
      network: "Messages, servers, clients, and their limits."
    }
  },
  {
    label: "Showcases",
    pages: {
      "prototypes/scene": "Models, entities, both cameras, and picking.",
      "prototypes/lighting": "The sun, point lights, shadows, glow, and transparency.",
      "prototypes/liquids": "Water, mud, and lava, with foam, ripples, and surfaces that meet.",
      "prototypes/effects": "Ambient occlusion, bloom, fog, depth of field, color grading, and light in the air.",
      "prototypes/images": "Characters and plants drawn as images, with light and shadows.",
      "prototypes/hd2d": "A village in 3D with characters in pixel art, by day and by night.",
      "prototypes/watermill": "One cinematic shot of a mill in HD-2D, with rays of sun, blur, and water.",
      "prototypes/assets": "Two scenes from a pack that a tool of the game prepares before.",
      "prototypes/particles": "Fire, smoke, rain, and other effects made of particles.",
      "prototypes/animation": "Clips, a skeleton, and fading from one clip to the next.",
      "prototypes/interface": "Controls, layout, text, dragging, and what a game shows.",
      "prototypes/input": "Actions, controllers, and changing the bindings.",
      "prototypes/audio": "Sounds and music, their volumes and positions, and a recording of the mix.",
      "prototypes/network": "A server, its clients, and why connections end.",
      "prototypes/authentication": "Accounts in a server, passwords, and tickets.",
      "prototypes/coverage": "Each capability of the modules, and the showcase that has it."
    }
  }
];

const DECLARED_SLUGS = DECLARED.flatMap((group) => Object.keys(group.pages));

/** Reads the title of a page, which is always its first line. */
export function pageTitle(body: string, page: string): string {
  const title = /^#\s+(.+)/.exec(body)?.[1];
  if (!title) {
    throw new Error(`${page} does not start with a title.`);
  }

  return title.replaceAll("`", "").trim();
}

/** Returns the navigation of a version, with only the pages it has. */
export function buildNavigation(pages: readonly PageRef[]): NavigationGroup[] {
  const titles = new Map(pages.map((page) => [page.slug, page.title]));
  return DECLARED.map((group) => ({
    label: group.label,
    items: Object.entries(group.pages).flatMap(([slug, description]) => {
      const title = titles.get(slug);
      return title ? [{ slug, title, description }] : [];
    })
  })).filter((group) => group.items.length > 0);
}

/** Compares the pages of every version, given as slugs, with the declared ones. */
export function checkNavigation(versions: ReadonlyMap<string, readonly string[]>): string[] {
  const declared = new Set(DECLARED_SLUGS);
  const found = new Set([...versions.values()].flat());
  const unused = DECLARED_SLUGS.filter((slug) => !found.has(slug));
  return [
    ...[...versions].flatMap(([version, slugs]) =>
      slugs
        .filter((slug) => slug !== "" && !declared.has(slug))
        .map((slug) => `${version}/${slug} is not in the navigation.`)
    ),
    ...unused.map((slug) => `${slug} is in the navigation, but no version has it.`)
  ];
}

export interface Neighbors {
  previous: PageRef | undefined;
  next: PageRef | undefined;
}

export function neighbors(groups: readonly NavigationGroup[], slug: string): Neighbors {
  const items = groups.flatMap((group) => group.items);
  const index = items.findIndex((item) => item.slug === slug);
  return index < 0 ? { previous: undefined, next: undefined } : { previous: items[index - 1], next: items[index + 1] };
}

/** The page to open when the reader changes the version: the same one, or the index when it does not exist there. */
export function pageInVersion(slug: string, slugs: ReadonlySet<string>): string {
  return slugs.has(slug) ? slug : "";
}
