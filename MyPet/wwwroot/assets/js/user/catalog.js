/* mypet shop catalogue: the details of every product (options such as size and colour, specifications and
   customer reviews). Used by user/shop.html (ratings on the cards), user/product.html (the product page) and
   user/cart.html (a product added with "Buy now"). The key is the product's page name: product.html?item=<key>.
   The back-end will read the same fields from the Products, ProductOptions and ProductReviews tables
   (database/01_create_mypet_database.sql).

   options:  { name, kind: 'color' | 'size' | 'choice', values: [{ label, price?, swatch? }] }
             a value with a price replaces the product price (e.g. a bigger bag); swatch names a --swatch-* token.
   ratings:  how many 5, 4, 3, 2 and 1-star reviews the product has; reviews: the latest ones, newest first. */
(function () {
  'use strict';
  var C = {};

  C['royal-canin-cat-food'] = {
    name: 'Royal Canin Cat Food', cat: 'Food', pet: 'Cats', price: 12, stock: 42, sku: 'FD-CAT-001', brand: 'Royal Canin',
    tone: 'c-shop', icon: 'bi-basket', contain: true, images: ['royal-canin-cat-food-sq.jpg', 'royal-canin-cat-food.jpg'],
    summary: 'Complete dry food for adult indoor cats, with balanced fibres for healthy digestion and less hairballs.',
    description: ['Made for adult cats that live mostly indoors, this complete food has the right energy for a calmer lifestyle and a blend of fibres that helps hairballs pass naturally.',
      'The kibble size and texture suit most adult cats. Introduce it slowly over 7 days by mixing it with the old food.'],
    highlights: ['Helps reduce hairball formation', 'Supports a healthy weight for indoor cats', 'Highly digestible proteins', 'Resealable bag keeps it fresh'],
    options: [
      { name: 'Size', kind: 'size', values: [{ label: '2 kg', price: 12 }, { label: '4 kg', price: 22 }, { label: '10 kg', price: 48 }] },
      { name: 'Flavour', kind: 'choice', values: [{ label: 'Chicken' }, { label: 'Salmon' }] }
    ],
    specs: [['Brand', 'Royal Canin'], ['Life stage', 'Adult cats, 1 to 7 years'], ['Main protein', 'Chicken or salmon'], ['Feeding', '50 to 70 g a day for a 4 kg cat'], ['Storage', 'Cool, dry place; close the bag after use'], ['Made in', 'France']],
    ratings: [96, 22, 6, 3, 1],
    reviews: [
      { name: 'Hala M.', stars: 5, date: '2026-10-28', option: '4 kg · Chicken', title: 'My picky cat finally eats', text: 'Mimi used to leave half her bowl. With this one she finishes every meal and her coat looks shinier after a month.', helpful: 14 },
      { name: 'Yazan A.', stars: 5, date: '2026-10-12', option: '10 kg · Salmon', title: 'Good value in the big bag', text: 'The 10 kg bag lasts our two cats about two months. Delivery to Irbid took two days.', helpful: 9 },
      { name: 'Rania T.', stars: 4, date: '2026-09-30', option: '2 kg · Chicken', title: 'Fewer hairballs', text: 'Noticeably fewer hairballs. One star less because the 2 kg bag runs out quickly.', helpful: 5 },
      { name: 'Omar S.', stars: 3, date: '2026-09-18', option: '2 kg · Salmon', title: 'OK, but my cat prefers chicken', text: 'Quality seems good but my cat was not a fan of the salmon. I will try chicken next time.', helpful: 2 }
    ]
  };

  C['interactive-cat-ball'] = {
    name: 'Interactive Cat Ball', cat: 'Toys', pet: 'Cats', price: 6, stock: 8, sku: 'TY-CAT-014', brand: 'PetPlay',
    tone: 'c-clinic', icon: 'bi-dribbble', contain: true, images: ['interactive-cat-ball.jpg'],
    summary: 'A self-rolling ball with a soft LED light that keeps indoor cats busy and active.',
    description: ['The ball rolls on its own and changes direction when it touches a wall or your cat\'s paw, so play feels like a real hunt.',
      'It switches off after 15 minutes of play to save battery and wakes up again with a touch.'],
    highlights: ['Moves on its own on carpet, tiles and wood', 'Automatic 15-minute sleep mode', 'USB rechargeable, about 2 hours of play per charge', 'Quiet motor'],
    options: [
      { name: 'Colour', kind: 'color', values: [{ label: 'Orange', swatch: 'orange' }, { label: 'Blue', swatch: 'blue' }, { label: 'Pink', swatch: 'pink' }] }
    ],
    specs: [['Diameter', '6.5 cm'], ['Material', 'ABS plastic, soft silicone shell'], ['Battery', 'USB rechargeable (cable included)'], ['Play time', 'About 2 hours per charge'], ['Suitable for', 'Kittens from 3 months and adult cats']],
    ratings: [41, 18, 7, 3, 2],
    reviews: [
      { name: 'Dana H.', stars: 5, date: '2026-10-30', option: 'Pink', title: 'Hours of fun', text: 'My kitten chases it around the flat every evening. The sleep mode is a great idea.', helpful: 7 },
      { name: 'Sami J.', stars: 4, date: '2026-10-05', option: 'Orange', title: 'Good but a bit loud on tiles', text: 'Works well on the rug. On tiles it is a little noisy at night, otherwise great.', helpful: 4 },
      { name: 'Lina K.', stars: 2, date: '2026-09-21', option: 'Blue', title: 'Battery could be better', text: 'Fun toy but I charge it almost every day. Cat loves it though.', helpful: 3 }
    ]
  };

  C['dog-care-shampoo'] = {
    name: 'Dog Care Shampoo', cat: 'Grooming', pet: 'Dogs', price: 9, stock: 0, sku: 'GR-DOG-007', brand: 'PawFresh',
    tone: 'c-daycare', icon: 'bi-droplet', contain: true, images: ['dog-care-shampoo.webp'],
    summary: 'A gentle, soap-free shampoo for sensitive skin, with natural oatmeal and aloe vera.',
    description: ['A mild, pH-balanced formula that cleans without drying the skin. Oatmeal calms itching and aloe vera keeps the coat soft.',
      'Wet the coat with warm water, massage a small amount in, leave it for two minutes and rinse well. Avoid the eyes.'],
    highlights: ['Soap-free and pH balanced for dogs', 'Good for sensitive and itchy skin', 'Light, fresh scent that lasts', 'Safe for puppies from 12 weeks'],
    options: [
      { name: 'Size', kind: 'size', values: [{ label: '250 ml', price: 6 }, { label: '500 ml', price: 9 }] },
      { name: 'Scent', kind: 'choice', values: [{ label: 'Oatmeal' }, { label: 'Lavender' }] }
    ],
    specs: [['Volume', '250 ml or 500 ml'], ['Key ingredients', 'Oatmeal, aloe vera, vitamin E'], ['Free from', 'Soap, parabens, artificial colours'], ['Suitable for', 'Dogs and puppies from 12 weeks'], ['Use', 'Every 3 to 4 weeks or when needed']],
    ratings: [52, 14, 3, 1, 0],
    reviews: [
      { name: 'Khaled B.', stars: 5, date: '2026-10-02', option: '500 ml · Oatmeal', title: 'Stopped the scratching', text: 'Rocky had itchy skin after the summer. Two baths with this and he stopped scratching. Please bring it back in stock!', helpful: 11 },
      { name: 'Noor A.', stars: 5, date: '2026-09-14', option: '250 ml · Lavender', title: 'Smells lovely', text: 'Gentle, rinses easily, and the lavender scent is not too strong.', helpful: 6 },
      { name: 'Faris Q.', stars: 4, date: '2026-08-29', option: '500 ml · Oatmeal', title: 'Good shampoo', text: 'Does the job well. A bit runny, so I use more than I expected.', helpful: 2 }
    ]
  };

  C['dog-walking-collar'] = {
    name: 'Dog Walking Collar', cat: 'Accessories', pet: 'Dogs', price: 8, stock: 36, sku: 'AC-DOG-021', brand: 'TrailPaws',
    tone: 'c-walking', icon: 'bi-link-45deg', contain: true, images: ['dog-walking-collar.jpg'],
    summary: 'A padded nylon collar with reflective stitching for safe evening walks.',
    description: ['Soft neoprene padding keeps it comfortable on long walks, and the reflective stitching makes your dog easy to see after sunset.',
      'The quick-release buckle and a strong metal D-ring for the lead make it easy to put on and take off.'],
    highlights: ['Reflective stitching for walks after dark', 'Padded inside, gentle on the neck', 'Quick-release buckle and metal D-ring', 'Easy to wash'],
    options: [
      { name: 'Colour', kind: 'color', values: [{ label: 'Red', swatch: 'red' }, { label: 'Navy', swatch: 'navy' }, { label: 'Black', swatch: 'black' }, { label: 'Mint', swatch: 'mint' }] },
      { name: 'Size', kind: 'size', values: [{ label: 'S · 25-35 cm', price: 8 }, { label: 'M · 35-45 cm', price: 8 }, { label: 'L · 45-55 cm', price: 10 }] }
    ],
    specs: [['Material', 'Nylon webbing, neoprene padding'], ['Buckle', 'Quick-release, D-ring in metal'], ['Neck sizes', 'S 25-35 cm, M 35-45 cm, L 45-55 cm'], ['Width', '2 cm (S), 2.5 cm (M and L)'], ['Care', 'Hand wash in warm water']],
    sizeGuide: 'Measure around your dog\'s neck where the collar sits, then add two fingers. Between two sizes? Choose the larger one.',
    ratings: [63, 15, 4, 1, 1],
    reviews: [
      { name: 'Omar K.', stars: 5, date: '2026-11-01', option: 'Mint · M · 35-45 cm', title: 'Great for night walks', text: 'I walk dogs every evening and the reflective stitching really shows in car lights. Solid buckle.', helpful: 16 },
      { name: 'Sara J.', stars: 5, date: '2026-10-19', option: 'Red · M · 35-45 cm', title: 'Comfortable and pretty', text: 'Rocky wears it all day without rubbing. The size guide was spot on.', helpful: 8 },
      { name: 'Hamza R.', stars: 4, date: '2026-10-03', option: 'Black · L · 45-55 cm', title: 'Good, runs slightly small', text: 'Quality is great. The L is a little tight on my husky, so size up if in doubt.', helpful: 6 }
    ]
  };

  C['small-bird-cage'] = {
    name: 'Small Bird Cage', cat: 'Accessories', pet: 'Birds', price: 18, stock: 6, sku: 'AC-BRD-003', brand: 'FeatherHome',
    tone: 'c-training', icon: 'bi-box', contain: true, images: ['small-bird-cage.webp'],
    summary: 'A bright cage for canaries, finches and budgies, with two perches, two feeders and a pull-out tray.',
    description: ['The narrow bar spacing keeps small birds safe, and the pull-out tray makes daily cleaning quick.',
      'Comes with two wooden perches and two feeding cups. The top handle lets you move it easily.'],
    highlights: ['Bar spacing of 1 cm, safe for small birds', 'Pull-out tray for easy cleaning', 'Two perches and two feeders included', 'Large front door'],
    options: [
      { name: 'Colour', kind: 'color', values: [{ label: 'White', swatch: 'white' }, { label: 'Black', swatch: 'black' }] },
      { name: 'Size', kind: 'size', values: [{ label: 'Small · 40×30×50 cm', price: 18 }, { label: 'Medium · 50×35×60 cm', price: 26 }] }
    ],
    specs: [['Dimensions', 'Small 40×30×50 cm, Medium 50×35×60 cm'], ['Bar spacing', '1 cm'], ['Material', 'Powder-coated metal, plastic base'], ['Included', '2 wooden perches, 2 feeding cups'], ['Suitable for', 'Canaries, finches, budgies (1 or 2 birds)']],
    ratings: [18, 9, 3, 1, 1],
    reviews: [
      { name: 'Mais D.', stars: 5, date: '2026-10-15', option: 'White · Medium · 50×35×60 cm', title: 'Perfect for two budgies', text: 'Easy to assemble in ten minutes. The tray slides out smoothly.', helpful: 4 },
      { name: 'Tareq N.', stars: 4, date: '2026-09-27', option: 'Black · Small · 40×30×50 cm', title: 'Nice cage', text: 'Good quality for the price. I added a third perch myself.', helpful: 2 },
      { name: 'Reem F.', stars: 3, date: '2026-09-02', option: 'White · Small · 40×30×50 cm', title: 'Small for a budgie', text: 'Fine for my canary, but I would take the medium one for budgies.', helpful: 5 }
    ]
  };

  C['vitamin-supplement'] = {
    name: 'Vitamin Supplement', cat: 'Grooming', pet: 'Dogs', price: 14, stock: 23, sku: 'GR-DOG-011', brand: 'VitaPet',
    tone: 'c-adoption', icon: 'bi-capsule', contain: true, images: ['vitamin-supplement.webp'],
    summary: 'Daily multivitamin chews for skin, coat and joint health, with omega-3 and biotin.',
    description: ['Tasty beef-flavoured chews with vitamins A, D and E, omega-3 fatty acids and biotin for a shiny coat and healthy skin.',
      'Give one chew a day per 10 kg of body weight. Ask your vet first if your dog is pregnant, nursing or on medication.'],
    highlights: ['Supports skin, coat and joints', 'Omega-3, biotin and vitamins A, D and E', 'Beef flavour dogs enjoy', 'For dogs from 6 months'],
    options: [
      { name: 'Pack', kind: 'size', values: [{ label: '60 chews', price: 14 }, { label: '120 chews', price: 25 }] }
    ],
    specs: [['Form', 'Soft chews, beef flavour'], ['Dose', '1 chew a day per 10 kg'], ['Active ingredients', 'Omega-3, biotin, vitamins A, D3 and E, zinc'], ['Suitable for', 'Dogs from 6 months'], ['Note', 'A supplement, not a medicine: ask your vet if your dog is unwell']],
    ratings: [27, 11, 4, 2, 1],
    reviews: [
      { name: 'Ruba S.', stars: 5, date: '2026-10-24', option: '120 chews', title: 'Shinier coat', text: 'After six weeks my golden\'s coat is much softer. He takes them like treats.', helpful: 6 },
      { name: 'Ali Z.', stars: 4, date: '2026-10-01', option: '60 chews', title: 'Dog likes the taste', text: 'Easy to give. Too early to judge the joints, but no problems so far.', helpful: 3 },
      { name: 'Mona H.', stars: 3, date: '2026-09-11', option: '60 chews', title: 'A bit pricey', text: 'Works but the small pack runs out fast for a big dog. Take the 120.', helpful: 4 }
    ]
  };

  C['premium-dog-food-5kg'] = {
    name: 'Premium Dog Food 5kg', cat: 'Food', pet: 'Dogs', price: 22, stock: 58, sku: 'FD-DOG-002', brand: 'NutriPaw',
    tone: 'c-shop', icon: 'bi-basket2', contain: false, images: ['premium-dog-food-5kg.jpg'],
    summary: 'Grain-free dry food with real meat as the first ingredient, for adult dogs of every size.',
    description: ['Real lamb or chicken comes first, with sweet potato and peas for slow-release energy. No wheat, corn or soy.',
      'Choose the small-breed kibble for dogs under 10 kg; it is smaller and easier to chew.'],
    highlights: ['Real meat as the first ingredient', 'Grain-free: no wheat, corn or soy', 'Omega-3 and 6 for skin and coat', 'Two kibble sizes for small and larger breeds'],
    options: [
      { name: 'Flavour', kind: 'choice', values: [{ label: 'Lamb & rice' }, { label: 'Chicken' }] },
      { name: 'Kibble', kind: 'choice', values: [{ label: 'Small breed' }, { label: 'Medium & large breed' }] }
    ],
    specs: [['Weight', '5 kg'], ['Life stage', 'Adult dogs, 1 year and over'], ['Protein', '26%'], ['Fat', '15%'], ['Feeding', '150 to 300 g a day for a 10 to 25 kg dog'], ['Made in', 'Spain']],
    ratings: [88, 24, 5, 2, 1],
    reviews: [
      { name: 'Ahmad T.', stars: 5, date: '2026-11-03', option: 'Lamb & rice · Medium & large breed', title: 'Best food we tried', text: 'Our shepherd had a sensitive stomach. Since switching, no more upsets.', helpful: 19 },
      { name: 'Sara J.', stars: 5, date: '2026-10-20', option: 'Chicken · Small breed', title: 'Small kibble is perfect', text: 'Rocky crunches the small kibble easily. Delivered next day in Amman.', helpful: 8 },
      { name: 'Basel M.', stars: 4, date: '2026-10-06', option: 'Chicken · Medium & large breed', title: 'Good quality', text: 'Great ingredients. I wish there was a 12 kg bag.', helpful: 5 },
      { name: 'Joud K.', stars: 2, date: '2026-09-15', option: 'Lamb & rice · Small breed', title: 'Bag arrived torn', text: 'The food is fine but the bag was damaged in delivery. Support replaced it quickly.', helpful: 3 }
    ]
  };

  C['cat-scratching-post'] = {
    name: 'Cat Scratching Post', cat: 'Toys', pet: 'Cats', price: 15, stock: 14, sku: 'TY-CAT-009', brand: 'PetPlay',
    tone: 'c-blog', icon: 'bi-tree', contain: false, images: [],
    summary: 'A sturdy sisal post with a soft top perch and a hanging toy, to save your sofa.',
    description: ['Natural sisal rope gives cats the rough texture they love to scratch, and the wide heavy base keeps the post steady.',
      'Place it near where your cat already scratches or sleeps, and reward them for using it.'],
    highlights: ['Natural sisal rope', 'Wide, heavy base that does not tip over', 'Plush top perch and hanging toy', 'Easy to assemble'],
    options: [
      { name: 'Colour', kind: 'color', values: [{ label: 'Beige', swatch: 'beige' }, { label: 'Grey', swatch: 'grey' }] },
      { name: 'Height', kind: 'size', values: [{ label: '60 cm', price: 15 }, { label: '90 cm', price: 24 }] }
    ],
    specs: [['Height', '60 cm or 90 cm'], ['Base', '40 × 40 cm'], ['Materials', 'Sisal rope, plush fabric, wood'], ['Includes', 'Hanging toy and screws'], ['Suitable for', 'Kittens and adult cats']],
    ratings: [34, 12, 5, 2, 1],
    reviews: [
      { name: 'Leen A.', stars: 5, date: '2026-10-26', option: 'Grey · 90 cm', title: 'The sofa is safe now', text: 'Both cats switched to the post within a week. Very stable.', helpful: 7 },
      { name: 'Hussein O.', stars: 4, date: '2026-10-08', option: 'Beige · 60 cm', title: 'Good post', text: 'Nice quality. My big cat would prefer the 90 cm version.', helpful: 2 }
    ]
  };

  C['bird-seed-mix'] = {
    name: 'Bird Seed Mix', cat: 'Food', pet: 'Birds', price: 5, stock: 70, sku: 'FD-BRD-004', brand: 'FeatherHome',
    tone: 'c-training', icon: 'bi-flower1', contain: false, images: [],
    summary: 'A cleaned, dust-free mix of millet, canary seed and oats for everyday feeding.',
    description: ['A balanced daily mix with vitamins added. Every batch is cleaned twice so there is little dust and no husks in the bag.',
      'Give fresh seeds every day and add fresh vegetables and greens a few times a week.'],
    highlights: ['Cleaned twice, low dust', 'Added vitamins and minerals', 'Two mixes for small and larger birds', 'Resealable bag'],
    options: [
      { name: 'Mix', kind: 'choice', values: [{ label: 'Canary & finch' }, { label: 'Budgie & cockatiel' }] },
      { name: 'Size', kind: 'size', values: [{ label: '500 g', price: 5 }, { label: '1 kg', price: 9 }] }
    ],
    specs: [['Weight', '500 g or 1 kg'], ['Ingredients', 'Millet, canary seed, oats, linseed'], ['Added', 'Vitamins A, D3, E'], ['Storage', 'Cool, dry place']],
    ratings: [22, 8, 2, 1, 0],
    reviews: [
      { name: 'Ibrahim S.', stars: 5, date: '2026-10-17', option: 'Budgie & cockatiel · 1 kg', title: 'Very clean seed', text: 'Much less dust than the seed I used to buy. My budgies love it.', helpful: 3 },
      { name: 'Hiba Y.', stars: 4, date: '2026-09-25', option: 'Canary & finch · 500 g', title: 'Good mix', text: 'My canaries eat it all. Good price too.', helpful: 1 }
    ]
  };

  C['aquarium-starter-kit'] = {
    name: 'Aquarium Starter Kit', cat: 'Accessories', pet: 'Fish', price: 35, stock: 4, sku: 'AC-FSH-001', brand: 'AquaLife',
    tone: 'c-adoption', icon: 'bi-water', contain: false, images: [],
    summary: 'Everything to start a small freshwater tank: glass tank, filter, LED light and a water conditioner.',
    description: ['The kit has a curved glass tank, a quiet internal filter, an LED lid and a bottle of water conditioner, so you only need gravel, plants and fish.',
      'Let the tank run for at least one week before adding fish, so the filter can build up good bacteria.'],
    highlights: ['Glass tank with LED lid', 'Quiet 3-stage filter', 'Water conditioner included', 'Ideal for a few small tropical fish or goldfish'],
    options: [
      { name: 'Size', kind: 'size', values: [{ label: '20 L', price: 35 }, { label: '40 L', price: 55 }] },
      { name: 'Colour', kind: 'color', values: [{ label: 'Black', swatch: 'black' }, { label: 'White', swatch: 'white' }] }
    ],
    specs: [['Volume', '20 L or 40 L'], ['Dimensions', '20 L: 40×22×28 cm, 40 L: 50×28×35 cm'], ['Filter', 'Internal 3-stage, 200 L/h'], ['Light', 'LED, day and night modes'], ['Included', 'Tank, lid, filter, light, water conditioner 100 ml']],
    ratings: [15, 7, 3, 1, 1],
    reviews: [
      { name: 'Zaid H.', stars: 5, date: '2026-10-29', option: '40 L · Black', title: 'Great starter tank', text: 'My son set it up with me in an hour. The filter is really quiet.', helpful: 5 },
      { name: 'Lama R.', stars: 4, date: '2026-10-09', option: '20 L · White', title: 'Nice light', text: 'Good kit. I bought a stronger heater separately for tropical fish.', helpful: 4 },
      { name: 'Majd F.', stars: 3, date: '2026-09-20', option: '20 L · Black', title: 'Small', text: 'Fine for goldfish but small. Go for 40 L if you have space.', helpful: 2 }
    ]
  };

  C['fish-flakes-200g'] = {
    name: 'Fish Flakes 200g', cat: 'Food', pet: 'Fish', price: 4, stock: 90, sku: 'FD-FSH-003', brand: 'AquaLife',
    tone: 'c-daycare', icon: 'bi-droplet-half', contain: false, images: [],
    summary: 'Daily flake food that floats, for tropical fish or goldfish, with colour-enhancing spirulina.',
    description: ['Thin flakes that float before slowly sinking, so fish at every level of the tank can eat. Spirulina brings out natural colours.',
      'Feed 2 to 3 times a day only as much as your fish eat in two minutes.'],
    highlights: ['Floating flakes for every level of the tank', 'Spirulina for brighter colours', 'Does not cloud the water', 'Two recipes: tropical or goldfish'],
    options: [{ name: 'Recipe', kind: 'choice', values: [{ label: 'Tropical' }, { label: 'Goldfish' }] }],
    specs: [['Weight', '200 g'], ['Protein', '46% (tropical), 40% (goldfish)'], ['Feeding', '2 to 3 times a day, what they eat in 2 minutes'], ['Storage', 'Close the lid tightly, keep dry']],
    ratings: [29, 9, 3, 1, 0],
    reviews: [
      { name: 'Yousef A.', stars: 5, date: '2026-10-22', option: 'Tropical', title: 'Clear water', text: 'My tetras love it and the water stays clear.', helpful: 2 },
      { name: 'Nadia M.', stars: 4, date: '2026-09-30', option: 'Goldfish', title: 'Good flakes', text: 'Lasts a long time for two goldfish.', helpful: 1 }
    ]
  };

  C['chew-bone-toy'] = {
    name: 'Chew Bone Toy', cat: 'Toys', pet: 'Dogs', price: 5, stock: 31, sku: 'TY-DOG-006', brand: 'TrailPaws',
    tone: 'c-walking', icon: 'bi-bandaid', contain: false, images: [],
    summary: 'A tough rubber bone with a bacon scent, for strong chewers and teething puppies.',
    description: ['Made of food-safe natural rubber with ridges that help clean teeth while your dog chews.',
      'Choose a size your dog cannot swallow and replace the toy when it shows deep marks. Always supervise play.'],
    highlights: ['Food-safe natural rubber', 'Ridges help clean teeth', 'Light bacon scent', 'Floats, so it is fun at the beach too'],
    options: [
      { name: 'Colour', kind: 'color', values: [{ label: 'Blue', swatch: 'blue' }, { label: 'Green', swatch: 'green' }, { label: 'Orange', swatch: 'orange' }] },
      { name: 'Size', kind: 'size', values: [{ label: 'S · up to 10 kg', price: 5 }, { label: 'M · 10-25 kg', price: 6 }, { label: 'L · over 25 kg', price: 7 }] }
    ],
    specs: [['Material', 'Natural rubber (BPA-free)'], ['Sizes', 'S 11 cm, M 14 cm, L 17 cm'], ['Scent', 'Bacon'], ['Care', 'Rinse with warm water'], ['Safety', 'Supervise play; replace when worn']],
    ratings: [47, 16, 6, 3, 2],
    reviews: [
      { name: 'Mohammad L.', stars: 5, date: '2026-10-31', option: 'Orange · L · over 25 kg', title: 'Survived my lab', text: 'Every other toy lasted a day. This one is two weeks in and still fine.', helpful: 10 },
      { name: 'Aya B.', stars: 4, date: '2026-10-11', option: 'Blue · S · up to 10 kg', title: 'Great for teething', text: 'Our puppy chews this instead of our shoes now.', helpful: 4 },
      { name: 'Tamer W.', stars: 2, date: '2026-09-16', option: 'Green · M · 10-25 kg', title: 'Too hard for my dog', text: 'My older dog lost interest because it is very hard. Good for strong chewers.', helpful: 2 }
    ]
  };

  // the numbers every page shows the same way: average to 1 decimal and the review count
  function stats(p) {
    var r = p.ratings, count = r[0] + r[1] + r[2] + r[3] + r[4];
    var avg = count ? (r[0] * 5 + r[1] * 4 + r[2] * 3 + r[3] * 2 + r[4]) / count : 0;
    return { count: count, avg: Math.round(avg * 10) / 10 };
  }
  function slug(name) { return name.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, ''); }
  function starsHtml(avg) {
    var out = '';
    for (var i = 1; i <= 5; i++) out += '<i class="bi ' + (avg >= i - 0.25 ? 'bi-star-fill' : avg >= i - 0.75 ? 'bi-star-half' : 'bi-star') + '"></i>';
    return out;
  }

  window.MP = window.MP || {};
  MP.catalog = { items: C, stats: stats, slug: slug, starsHtml: starsHtml };
})();
