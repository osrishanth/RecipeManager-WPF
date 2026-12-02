# Railway Passenger Information Verification System

# Passenger details
def passenger_name():
    name = input("Enter passenger name: ")
    name = name.strip()
    name = name.title()

    if name == "":
        print("Invalid passenger name")
        return False

    words = name.split()

    print("Passenger Name:", name)
    print("First Name:", words[0])
    print("Last Name:", words[-1])

    count = len(name.replace(" ", ""))
    print("Character Count:", count)

    return True


# PNR details
def pnr_check():
    pnr = input("Enter PNR number: ")
    pnr = pnr.strip()

    if len(pnr) == 10 and pnr.isdigit():
        print("Valid PNR")
        return True
    else:
        print("Invalid PNR")
        return False


# Train Number details
def train_check():
    train = input("Enter train number: ")
    train = train.strip()

    if train != "" and train.isdigit():
        print("Valid Train Number")
        return True
    else:
        print("Invalid Train Number")
        return False


# Station details
def station_check():
    board = input("Enter boarding station: ")
    dest = input("Enter destination station: ")

    board = board.strip().title()
    dest = dest.strip().title()

    if board.lower() == dest.lower():
        print("Both stations are same")
        return False

    print("Boarding Station:", board)
    print("Destination Station:", dest)

    return True


# Main Program
print("RAILWAY RESERVATION SYSTEM")

a = passenger_name()
b = pnr_check()
c = train_check()
d = station_check()

if a and b and c and d:
    print("\n----- RAILWAY TICKET -----")
    print("Booking Confirmed")
else:
    print("\nBooking Failed")
    print("No Confirmed Ticket Generated")