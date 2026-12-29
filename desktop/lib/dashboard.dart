part of 'main.dart';

class DashboardPage extends StatelessWidget {
  const DashboardPage({
    super.key,
    required this.api,
    required this.name,
    required this.onLogout,
  });
  final SkiHubApi api;
  final String name;
  final VoidCallback? onLogout;

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(
      title: const Text('SkiHub administracija'),
      actions: [
        const ThemeToggleButton(),
        Center(child: Text(name)),
        const SizedBox(width: 16),
        TextButton.icon(
          onPressed: onLogout,
          icon: const Icon(Icons.logout),
          label: const Text('Odjavi se'),
        ),
        const SizedBox(width: 16),
      ],
    ),
    body: Center(
      child: SingleChildScrollView(
        padding: const EdgeInsets.all(32),
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 1000),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                'Dobro došli, $name',
                style: Theme.of(context).textTheme.headlineMedium,
              ),
              const SizedBox(height: 8),
              const Text('Odaberite dio poslovanja kojim želite upravljati.'),
              const SizedBox(height: 32),
              Wrap(
                spacing: 20,
                runSpacing: 20,
                children: [
                  _DashboardCard(
                    icon: Icons.shopping_bag_outlined,
                    title: 'Prodaja',
                    description:
                        'Proizvodi, fotografije, veličine i prodajne zalihe.',
                    onOpen: () => Navigator.push(
                      context,
                      MaterialPageRoute<void>(
                        builder: (_) => CatalogPage(
                          api: api,
                          name: name,
                          onLogout: () {
                            Navigator.pop(context);
                            onLogout?.call();
                          },
                        ),
                      ),
                    ),
                  ),
                  _DashboardCard(
                    icon: Icons.receipt_long_outlined,
                    title: 'Narudžbe',
                    description:
                        'Pregled narudžbi, dostava i lično preuzimanje.',
                    onOpen: () => Navigator.push(
                      context,
                      MaterialPageRoute<void>(
                        builder: (_) => OrdersPage(
                          api: api,
                          name: name,
                          onLogout: () {
                            Navigator.pop(context);
                            onLogout?.call();
                          },
                        ),
                      ),
                    ),
                  ),
                  _DashboardCard(
                    icon: Icons.downhill_skiing,
                    title: 'Rentanje',
                    description: 'Rezervacije opreme, izdavanje i povrat.',
                    onOpen: () => Navigator.push(
                      context,
                      MaterialPageRoute<void>(
                        builder: (_) => RentalsPage(
                          api: api,
                          name: name,
                          onLogout: () {
                            Navigator.pop(context);
                            onLogout?.call();
                          },
                        ),
                      ),
                    ),
                  ),
                  _DashboardCard(
                    icon: Icons.confirmation_number_outlined,
                    title: 'Ski-karte',
                    description:
                        'Vrste karata, cijene i trajanje po skijalištu.',
                    onOpen: () => Navigator.push(
                      context,
                      MaterialPageRoute<void>(
                        builder: (_) => SkiPassesPage(
                          api: api,
                          name: name,
                          onLogout: () {
                            Navigator.pop(context);
                            onLogout?.call();
                          },
                        ),
                      ),
                    ),
                  ),
                ],
              ),
            ],
          ),
        ),
      ),
    ),
  );
}

class _DashboardCard extends StatelessWidget {
  const _DashboardCard({
    required this.icon,
    required this.title,
    required this.description,
    required this.onOpen,
  });
  final IconData icon;
  final String title, description;
  final VoidCallback onOpen;

  @override
  Widget build(BuildContext context) => SizedBox(
    width: 290,
    height: 220,
    child: Card(
      elevation: 1,
      child: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Icon(icon, size: 36, color: const Color(0xff146589)),
            const SizedBox(height: 14),
            Text(title, style: Theme.of(context).textTheme.titleLarge),
            const SizedBox(height: 6),
            Expanded(child: Text(description)),
            FilledButton.tonal(onPressed: onOpen, child: const Text('Otvori')),
          ],
        ),
      ),
    ),
  );
}
